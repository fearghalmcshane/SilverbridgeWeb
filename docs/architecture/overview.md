# Architecture overview

Silverbridge Web is a **modular monolith**: one ASP.NET Core Minimal API process hosts every backend module, and a Blazor Interactive Server WebUI is the public website. The .NET Aspire AppHost defines the topology both locally and in production.

## Runtime topology

Source: [src/Aspire/SilverbridgeWeb.AppHost/Program.cs](../../src/Aspire/SilverbridgeWeb.AppHost/Program.cs)

| Resource | Kind | Notes |
|---|---|---|
| `postgres` → database `silverbridgeDb` | Azure PostgreSQL Flexible Server | Runs as a container locally (`RunAsContainer`) with a data volume and pgAdmin on host port **5050**. In publish mode it uses password auth (`PostgresUser` / `PostgresPassword` parameters). |
| `storage` → blob container `newsMedia` (`news-media`) | Azure Storage | Azurite emulator locally (blob port **10000**). See [blob-storage.md](../integrations/blob-storage.md). |
| `redis` | Redis container | Data volume. Backs the distributed cache. |
| `silverbridgeweb-migrator` | .NET project ([src/Backend/SilverbridgeWeb.Migrator](../../src/Backend/SilverbridgeWeb.Migrator)) | Applies every module's EF Core migrations, runs the Clerk user backfill (enabled only outside publish mode), then exits. See [persistence.md](persistence.md#the-migrator). |
| `silverbridgeweb-api` | .NET project ([src/Backend/API/SilverbridgeWeb.Api](../../src/Backend/API/SilverbridgeWeb.Api)) | **Private**. Uses `WaitFor(redis)` and `WaitForCompletion(migrator)`, so it never migrates on startup. References `silverbridgeDb`, `newsMedia` and `redis`. Secrets arrive as environment variables. Health check: `/health`. |
| `silverbridgeweb-webui` | .NET project ([src/Frontend/SilverbridgeWeb.WebUI](../../src/Frontend/SilverbridgeWeb.WebUI)) | The **only** resource with external endpoints (`WithExternalHttpEndpoints`). Uses `WaitFor(api)`. Published with the custom domain `silverbridgeharps.club`. |

Startup order: `postgres` → `migrator` (runs to completion) → `api` (which also waits for `redis`) → `webui`.

Secrets are Aspire parameters (`builder.AddParameter(..., secret: true)`) injected as environment variables, for example `Clerk__Authority`, `TeamTally__WebhookSigningSecret`, `Foireann__PrimaryApiKey` and `Payments__Stripe__SecretKey`. The API also receives `Payments__PublicBaseUrl`: the WebUI `https` endpoint locally, or `https://<custom domain>` when published. The Container Apps environment name comes from the `ACA_ENVIRONMENT_NAME` environment variable (default `silverbridgeweb-env`).

[ServiceDefaults](../../src/Aspire/SilverbridgeWeb.ServiceDefaults) adds OpenTelemetry, health checks (`/health`, `/alive`), service discovery and the standard HTTP resilience handler to every `HttpClient`.

## Request flow

1. A browser talks only to the WebUI (Blazor Interactive Server over a SignalR circuit). Sign-in uses Clerk OpenID Connect with a cookie session (`/authentication/login`, `/authentication/logout`).
2. WebUI components call the API through typed clients in [Services/ApiClients](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients) with base address `https+http://silverbridgeweb-api/` (Aspire service discovery). Clients that need the user's identity add [`AuthorizationHandler`](../../src/Frontend/SilverbridgeWeb.WebUI/Authentication/AuthorizationHandler.cs), which forwards the saved Clerk `access_token` as a bearer token.
3. The API validates the Clerk JWT, adds the user's permissions from the Users module to the principal, and maps the request to an `IEndpoint`. The endpoint sends a command or query through `ISender` and builds the response with `result.Match(Results.Ok, ApiResults.Problem)`. See [modules.md](modules.md).
4. Handlers persist through the module's `DbContext`. Domain events are written to the module outbox in the same transaction and later published as integration events to other modules' inboxes. See [messaging.md](messaging.md).
5. External webhooks (Clerk, Team Tally, Stripe) arrive at public WebUI paths under `/webhooks/...`. Relays in [Services/Webhooks](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks) forward the raw body and signature headers to the private API. The relays opt out of HTTP resilience because the provider owns retries. See [ADR 0007](../decisions/0007-webui-relays-webhooks.md).

| Public WebUI path | Private API route | Forwarded signature header(s) |
|---|---|---|
| `/webhooks/clerk` | `users/webhooks/clerk` | `svix-id`, `svix-timestamp`, `svix-signature` |
| `/webhooks/team-tally` | `matches/webhooks/team-tally` | `TeamTally-Signature` |
| `/webhooks/stripe` | `payments/webhooks/stripe` | `Stripe-Signature` |

In Development, the API also maps OpenAPI and the Scalar API reference (`MapOpenApi`, `MapScalarApiReference`).

## System overview

```mermaid
graph TB
    User(["User / Browser"])
    Clerk(["Clerk\n(Auth)"])
    Foireann(["Foireann API\n(External)"])
    TeamTally(["Team Tally\n(Match webhooks)"])
    Stripe(["Stripe\n(Payments)"])
    FSL(["FSL ScoreConnect\n(Live score feed)"])

    subgraph Azure Container Apps
        WebUI["Blazor WebUI"]
        Migrator["Migrator\n(runs once)"]
        API["ASP.NET Core API"]

        subgraph Modules
            Users["Users"]
            Events["Events"]
            Ticketing["Ticketing"]
            Attendance["Attendance"]
            Bookings["Bookings"]
            News["News"]
            Matches["Matches"]
            Payments["Payments"]
            Social["Social"]
            FoireannMod["Foireann"]
        end
    end

    subgraph Azure Managed Services
        PG[("PostgreSQL\nFlexible Server")]
        Redis[("Redis Cache")]
        Blob[("Blob Storage\nnews-media")]
    end

    User -->|"HTTPS"| WebUI
    User -->|"OIDC sign-in"| Clerk
    User -->|"Media by URL"| Blob
    User -->|"Widget polling"| FSL
    WebUI -->|"OIDC"| Clerk
    WebUI -->|"REST"| API
    WebUI -->|"Board status"| FSL
    Clerk -->|"Signed webhook"| WebUI
    TeamTally -->|"Signed webhook"| WebUI
    Stripe -->|"Signed webhook"| WebUI
    WebUI -->|"Webhook relay"| API
    API -->|"JWT validation"| Clerk
    API --> Modules
    Migrator -->|"Migrations"| PG
    Modules --> PG
    Modules --> Redis
    News --> Blob
    Payments -->|"Checkout / API"| Stripe
    FoireannMod -->|"REST"| Foireann
```

## Module internal architecture

Each module uses Clean Architecture layers. Commands and queries flow through CQRS, and modules communicate only through integration events via the outbox/inbox pattern.

```mermaid
graph LR
    subgraph "HTTP Request"
        EP["Presentation\n(IEndpoint)"]
    end

    subgraph "Module"
        direction TB
        APP["Application\n(Commands / Queries)"]
        DOM["Domain\n(Entities / Events)"]
        INFRA["Infrastructure\n(EF Core / Repos)"]

        EP -->|"ISender.Send()"| APP
        APP -->|"uses"| DOM
        INFRA -->|"implements"| APP
        INFRA -->|"persists"| DOM
    end

    subgraph "Outbox / Inbox"
        OUT["outbox_messages"]
        IN["inbox_messages"]
        BG["Quartz jobs\n(ProcessOutboxJob / ProcessInboxJob)"]
    end

    subgraph "Other Module"
        HANDLER["IIntegrationEventHandler"]
    end

    DOM -->|"DomainEvent"| OUT
    OUT --> BG
    BG -->|"IEventBus.PublishAsync"| IN
    IN --> HANDLER
```

## Related

- [modules.md](modules.md): layers, CQRS, endpoints, adding a module
- [messaging.md](messaging.md): events and the cross-module event map
- [persistence.md](persistence.md): schemas, migrations, migrator
- [ADR 0001](../decisions/0001-modular-monolith.md): why a modular monolith
