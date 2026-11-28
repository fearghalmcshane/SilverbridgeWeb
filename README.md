# Silverbridge Harps GFC Website

The official website for Silverbridge Harps GFC — a GAA club in County Armagh. The application handles event management, ticketing, attendance tracking, news, bookings, and club administration.

## Tech Stack

| Layer         | Technology                        |
| ------------- | --------------------------------- |
| Runtime       | .NET 11                           |
| Backend API   | ASP.NET Core Minimal APIs         |
| Frontend      | Blazor Interactive Server (MudBlazor UI) |
| Database      | PostgreSQL (per-module schemas)   |
| Cache         | Redis                             |
| Auth          | Clerk (JWT / OpenID Connect)      |
| Hosting       | Azure Container Apps              |
| Orchestration | .NET Aspire                       |

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for local containers via Aspire)
- A [Clerk](https://clerk.com) account with an application configured

## Getting Started

```bash
# Restore dependencies
dotnet restore

# Run locally with Aspire (spins up PostgreSQL, Redis, API, and WebUI)
dotnet run --project src/Aspire/SilverbridgeWeb.AppHost
```

The Aspire dashboard will open automatically. pgAdmin is available at `http://localhost:5050`.

### Required Parameters

The following parameters must be set before running (via `appsettings.Development.json` or environment variables):

| Parameter                      | Description                         |
| ------------------------------ | ----------------------------------- |
| `clerk-authority`              | Your Clerk issuer URL               |
| `clerk-webhook-signing-secret` | Clerk webhook signing secret        |
| `team-tally-webhook-signing-secret` | Team Tally webhook signing secret |
| `clerk-client-id`              | Clerk OIDC client ID (frontend)     |
| `clerk-client-secret`          | Clerk OIDC client secret (frontend) |
| `foireann-primary-api-key`     | Foireann API primary key            |
| `foireann-secondary-api-key`   | Foireann API secondary key          |
| `stripe-secret-key`            | Stripe secret API key (`sk_test_…` locally) |
| `stripe-webhook-signing-secret` | Stripe webhook signing secret (`whsec_…`) |

## Build & Test

```bash
# Build
dotnet build

# Build (Release)
dotnet build --configuration Release

# Run all tests (global.json opts into Microsoft Testing Platform mode; use xUnit
# filters such as --filter-class / --filter-not-namespace instead of VSTest --filter)
dotnet test

# Frontend component tests
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests

# Frontend browser tests (install the matching Chromium after building)
pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Debug/net11.0/playwright.ps1 install chromium
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests

# Architecture tests only
dotnet test --project test/SilverbridgeWeb.ArchitectureTests

# Tests for a specific module
dotnet test --project src/Backend/Modules/Users/test/SilverbridgeWeb.Modules.Users.ArchitectureTests
```

Integration tests require Docker. The Playwright installation path above assumes a Debug build;
use `Release` instead when running the Release build.

### .NET 11 upgrade verification

The solution targets `net11.0` centrally in `Directory.Build.props`. CI and the production
workflow use the .NET 11 SDK; `global.json` selects Microsoft Testing Platform but does not
pin an SDK version. The Aspire AppHost SDK and hosting packages are versioned separately.
The current AppHost SDK emits `ASPIRE012` because `Aspire.AppHost.Sdk` is obsolete; review
its migration guidance before removing it. A single-file AppHost would be a separate change.

Before promoting an upgrade, run the Release build, the non-browser tests (including the
Docker-backed integration tests), and the Playwright browser tests. Review the mixed EF Core
and Aspire package versions in `Directory.Packages.props` and verify migration and deployment
behavior in an appropriate environment; a successful build alone does not establish runtime
or deployment compatibility.

## Architecture

The application is a **modular monolith** with a vertical slice architecture inside each module, deployed as a single container to Azure Container Apps.

### Frontend design system

The WebUI uses a custom MudBlazor theme based on Silverbridge blue (`#263C9F`) and yellow (`#FCCF02`). Light and dark modes follow the user's system preference by default, with a locally persisted manual override. If browser storage is unavailable, the selected theme remains in effect for the current page session but cannot be restored after a reload.

- Theme tokens and palettes: `src/Frontend/SilverbridgeWeb.WebUI/Theme/`
- Shared page patterns: `src/Frontend/SilverbridgeWeb.WebUI/Components/Shared/`
- Global foundations: `src/Frontend/SilverbridgeWeb.WebUI/wwwroot/css/app.css`
- Page-specific responsive styling: scoped `.razor.css` files

New pages should use `PageHeader`, `SectionHeader`, and `StatePanel`, provide one semantic `h1`, preserve visible keyboard focus, and remain usable from 320px wide without horizontal scrolling.

### Live score (FSL ScoreConnect)

`/live-score` embeds the FSL ScoreConnect widget (`wwwroot/js/fslScoreboard.js`), which polls the club's pitchside board from the browser. Separately, the WebUI server reads the same board status through `LiveScoreStatusService` (`Services/ScoreConnect/`) to drive the "Live score" nav badge, the home page "Live now" banner, the page's "No game on right now" empty state, and `ClubScoreboard` — our own Blazor scoreboard design, currently shown as a preview below the FSL widget. The status is cached in memory (3s by default) and shared by all visitors; `ClubScoreboard` refreshes every 3s (ticking the clock locally each second) and the badge, banner and page every 30s.

Defaults target the Silverbridge board and can be overridden with a `ScoreConnect` configuration section (`ApiBaseUrl`, `PublishableKey`, `BoardId`, `CacheDuration`, `RefreshInterval`, `ScoreboardRefreshInterval`, `ShowPeriod`). The publishable key is FSL's public browser key, not a secret.

Concurrent server-side cache misses are coordinated per board across provider instances. Provider failures, including resilience timeouts and open circuits, are logged and cached as unavailable; caller cancellation still propagates.

The feed's `status`/`online` fields reflect the ScoreConnect box's internet connection, not whether the board itself is powered on, so "Live" can show while the board is off. To take the site out of live mode, switch off the ScoreConnect box: `online` becomes `false` (with `status` left at `live`), which the site treats as offline — no nav badge or home banner, and the page shows its empty state. Likewise the `period` field reads `H1` even with the board off, so `ClubScoreboard` hides the half/period label unless `ShowPeriod` is enabled (pending confirmation from FSL that it tracks the match).

### System Overview

```mermaid
graph TB
    User(["User / Browser"])
    Clerk(["Clerk\n(Auth)"])
    Foireann(["Foireann API\n(External)"])
    TeamTally(["Team Tally\n(Match webhooks)"])

    subgraph Azure Container Apps
        WebUI["Blazor WebUI"]
        API["ASP.NET Core API"]

        subgraph Modules
            Users["Users"]
            Events["Events"]
            Ticketing["Ticketing"]
            Attendance["Attendance"]
            Bookings["Bookings"]
            News["News"]
            Matches["Matches"]
            FoireannMod["Foireann"]
        end
    end

    subgraph Azure Managed Services
        PG[("PostgreSQL\nFlexible Server")]
        Redis[("Redis Cache")]
    end

    User -->|"HTTPS"| WebUI
    TeamTally -->|"Signed webhook"| WebUI
    WebUI -->|"Webhook relay"| API
    User -->|"Auth"| Clerk
    WebUI -->|"REST"| API
    WebUI -->|"OIDC"| Clerk
    API -->|"JWT validation"| Clerk
    API --> Modules
    API -->|"Webhooks"| Clerk
    Modules --> PG
    Modules --> Redis
    FoireannMod -->|"REST"| Foireann
```

### Module Internal Architecture

Each module is internally structured with Clean Architecture layers. Commands and queries flow through CQRS, and cross-module communication happens exclusively through integration events via an outbox/inbox pattern.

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
        OUT["OutboxMessages"]
        IN["InboxMessages"]
        BG["Background\nProcessor"]
    end

    subgraph "Other Module"
        HANDLER["IIntegrationEventHandler"]
    end

    DOM -->|"DomainEvent"| OUT
    OUT --> BG
    BG -->|"IEventBus.PublishAsync"| IN
    IN --> HANDLER
```

### Modules

| Module         | Responsibility                             |
| -------------- | ------------------------------------------ |
| **Users**      | User management and authentication         |
| **Events**     | Event creation and management              |
| **Ticketing**  | Ticket sales and management                |
| **Attendance** | Attendance tracking                        |
| **Bookings**   | Facility and resource bookings             |
| **News**       | News and announcements                     |
| **Matches**    | Completed match capture from Team Tally    |
| **Payments**   | Card and Direct Debit payments via Stripe  |
| **Foireann**   | Integration with the Foireann GAA platform |

### Module Layer Structure

Each module follows **Clean Architecture** with layer dependencies enforced by architecture tests:

```
Module.Domain/              # Entities, value objects, domain events
Module.Application/         # Commands, queries, handlers, validators
Module.Infrastructure/      # EF Core DbContext, repositories, outbox/inbox
Module.Presentation/        # Minimal API endpoints (IEndpoint)
Module.IntegrationEvents/   # Events shared with other modules
Module.ArchitectureTests/   # NetArchTest layer boundary rules
```

**Dependency rules**: Domain ← Application ← Infrastructure, Presentation

### CQRS

All operations go through a custom `ISender` (backed by `MessageDispatcher` in `Common.Application`):

- Commands modify state and return `Result<T>`
- Queries read state and return `Result<T>` or data
- Handlers live in the `Application` layer
- Validation via `FluentValidation`

### Cross-Module Communication

Modules are isolated — they never reference each other directly. Communication uses **integration events**:

1. Aggregate raises a domain event
2. Domain event handler publishes an integration event via `IEventBus`
3. Target module consumes it via `IIntegrationEventHandler<T>` through the inbox pattern

**Outbox**: domain events → `OutboxMessages` table → background processor → `IEventBus.PublishAsync`  
**Inbox**: integration events → `InboxMessages` table → idempotent `IIntegrationEventConsumer<T>`

### Database

Each module owns its own PostgreSQL schema (e.g. `users`, `events`, `ticketing`). Migrations are per-module under `Module.Infrastructure/Database/Migrations/`.

### Team Tally webhooks

Configure Team Tally to POST `match.completed` events to
`https://silverbridgeharps.club/webhooks/team-tally`. The public WebUI forwards the
unchanged payload and `TeamTally-Signature` header to the private API at
`matches/webhooks/team-tally`. The relay does not forward browser credentials or
retry deliveries; Team Tally owns delivery retries. Both hops enforce a 1 MiB
body limit, including requests without a content length.

The API authenticates the raw body before parsing it. The signature contract is
`TeamTally-Signature: t=<Unix seconds>,v1=<signature>`, where `v1` is a 64-character
hexadecimal HMAC digest (Base64 encoding is also accepted for compatibility).
The signature
is HMAC-SHA256 over the UTF-8 timestamp, a literal `.`, and the original body bytes,
using the raw UTF-8 signing secret. Whitespace around comma-separated header
components is accepted. Timestamps must be within five minutes of the
server clock in either direction. JSON reformatting changes the signature.
The JSON event ID is independent of the signature timestamp. An old sample
timestamp must be replaced and signed again when testing a delivery.

Set the secret in the AppHost's local user secrets as
`Parameters:team-tally-webhook-signing-secret`; Aspire supplies it only to the API
as `TeamTally__WebhookSigningSecret`. For production, configure the
`ASPIRE_TEAM_TALLY_WEBHOOK_SIGNING_SECRET` GitHub environment secret, which the
deployment workflow passes to Aspire. Never put the value in module JSON files.
Missing configuration fails validation rather than accepting unsigned requests.
Before activating production deliveries, check a real Team Tally signed delivery
against this contract and confirm the provider's retry policy.

Completed match payloads contain `data.match`. The `team` and `opponent` objects
each contain flat `goals`, `points`, `total` fields and a display string in `score`.
The Matches module owns `matches.match_completions`. It stores a queryable
snapshot of match metadata and both team/opponent scores, provider IDs/version,
three distinct timestamps (provider event creation, match end, server receipt),
and the original JSON, including extra fields. The **first verified, valid
completion per Team Tally match wins**. Repeated deliveries, even with different
event IDs or changed scores, return success without another row, overwrite, or
event. Reusing an event ID for a different match is a conflict. Compatible
payload versions are accepted without a version-date whitelist.

Invalid signatures return 401, malformed completed-match payloads or fields
exceeding storage limits return 400,
oversized requests return 413, and storage failures return a non-success response.
Signed `ping` test events return 200 and are explicitly logged without storing
a match or raising an event. Pings still require a valid, current signature;
the payload's `created_at` is not the signature timestamp. Rejection logs
distinguish a missing/malformed signature, an expired timestamp, and a digest
mismatch, without logging signatures, secrets, or payloads.
Verified unsupported events, including `result.amended`, are logged and
acknowledged without storage. Amendments, local team/coach mapping, player
statistics, and UI are not implemented.

The completion and its domain outbox event commit together before returning 200.
The Matches outbox publishes `MatchCompletedIntegrationEvent` with a stable ID
and typed snapshot, without the original JSON. Delivery is **at-least-once**:
consumers must be idempotent. Adding a subscriber later does not deliver
historical events automatically. Persisted completions are the source for a
future explicit backfill.

**News match reports**: the News module consumes `MatchCompletedIntegrationEvent`
through its inbox and creates a **Draft** match report in the *Match Reports*
category for manual review and publishing (there is no auto-publish setting yet).
The author is shown as "Team Tally". The headline, summary, slug and placeholder
content are generated from the result (e.g. "Silverbridge Harps beat Armagh
Harps in Championship Final"). Match details (home/away team, goals, points,
competition, venue and match date) are filled from the snapshot. A venue type
of `away` makes the opponent the home team; `home`, neutral or missing makes the
club the home team. Each report records its source (`TeamTally` plus the provider
match ID) behind a unique index, so redelivered or repeated events for the same
match never create a second report. Earlier completions are not backfilled.

Matches-only outbox settings live in `modules.matches.json`. Failed publication
uses persisted exponential backoff and **five total attempts**. Successful
messages get `processed_on_utc`; exhausted messages remain unprocessed with
`exhausted_on_utc` and their latest `error`. Logs identify failed/exhausted message
IDs without logging webhook payloads or secrets. Existing modules' outbox
behavior is unchanged. Inspect exhausted messages in PostgreSQL:

```sql
SELECT id, attempt_count, exhausted_on_utc, error
FROM matches.outbox_messages
WHERE exhausted_on_utc IS NOT NULL
ORDER BY exhausted_on_utc;
```

After resolving the failure, replay one explicitly identified message:

```sql
UPDATE matches.outbox_messages
SET attempt_count = 0,
    next_attempt_on_utc = NULL,
    exhausted_on_utc = NULL,
    error = NULL
WHERE id = '<message UUID>'
  AND processed_on_utc IS NULL
  AND exhausted_on_utc IS NOT NULL;
```

Keep its original ID/content and successful `matches.outbox_message_consumers`
markers. A crash between publication and committing retry state may cause
redelivery; a database outage may prevent recording an attempt.

Focused validation (PostgreSQL integration tests require a running Docker engine):

```powershell
dotnet test src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.UnitTests
dotnet test src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.IntegrationTests
dotnet test src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.ArchitectureTests
dotnet test src\Frontend\test\SilverbridgeWeb.WebUI.ComponentTests --filter-class "*WebhookRelayTests"
dotnet test test\SilverbridgeWeb.ArchitectureTests
```

### Payments (Stripe)

The Payments module collects money for other modules. It never decides *what* is being paid for; a requesting module asks, and Payments reports the outcome. Payers use Stripe's hosted Checkout page, so card and bank details never reach this site.

**Asking for a payment.** A module references `SilverbridgeWeb.Modules.Payments.IntegrationEvents`, generates a ULID for the request, publishes `PaymentRequestedIntegrationEvent` (source, its own reference, payer, GBP lines in pence, `OneOff` or `MonthlySubscription`) and sends the user to `/payments/{paymentRequestId}`. That page waits briefly for the request to arrive through the inbox, then redirects to Stripe.

**Hearing back.** Payments publishes `PaymentSucceeded`, `PaymentFailed`, `PaymentExpired`, `PaymentRefunded`, `PaymentRefundFailed` (with `WasReversed` set when an earlier `PaymentRefunded` is undone, for example when the payer's bank returns the money) and, for monthly payments, `SubscriptionActivated`, `SubscriptionPaymentSucceeded`, `SubscriptionPaymentFailed` and `SubscriptionCancelled`. Every outcome carries `Source` and `SourceReference`; consumers ignore events whose `Source` is not theirs. A module can also publish `PaymentRequestCancelledIntegrationEvent`, `RefundRequestedIntegrationEvent` and `SubscriptionCancellationRequestedIntegrationEvent`. A monthly subscription's identifier is the identifier of the request that started it.

**Webhooks.** Stripe calls the public WebUI at `/webhooks/stripe`, which relays the raw body and the `Stripe-Signature` header to the API (`POST payments/webhooks/stripe`). The API verifies the signature, stores the event once in `payments.provider_webhook_events` and answers straight away. `ProcessProviderWebhooksJob` applies stored events; an event that refers to something not recorded yet is retried with back-off (`Payments:Webhooks:MaxAttempts`). `ReconcilePendingPaymentsJob` asks Stripe about any checkout that should have finished but has not been heard from, in case a webhook never arrives.

**Stripe dashboard setup (once per environment):**

1. Create a webhook endpoint for `https://<site>/webhooks/stripe` with these events: `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `checkout.session.async_payment_failed`, `checkout.session.expired`, `refund.created`, `refund.updated`, `refund.failed`, `customer.subscription.created`, `customer.subscription.updated`, `customer.subscription.deleted`, `invoice.paid`, `invoice.payment_failed`. Store its signing secret as `stripe-webhook-signing-secret`.
2. Under payment methods, enable Cards (which includes Apple Pay and Google Pay) and Bacs Direct Debit. Checkout offers whatever is enabled.
3. Turn on customer emails for successful payments and refunds so payers get receipts.
4. Configure the customer portal (Settings → Billing → Customer portal) so payers can update card or bank details and cancel monthly payments.

**Trying it locally.** Set `Parameters:stripe-secret-key` to a test key, run `stripe listen --forward-to https://localhost:<webui-port>/webhooks/stripe` and use the `whsec_…` it prints as `Parameters:stripe-webhook-signing-secret`. In Development the API maps `POST payments/dev/requests` (body `{ "description": "Test", "amountMinor": 1500 }`, optional `"kind": 1` for monthly), which asks the signed-in user for a payment exactly as a module would and returns the `/payments/{id}` address. Pay with `4242 4242 4242 4242`, decline with `4000 0000 0000 0002`, or test Bacs with sort code `10-88-00` and account `00012345`.

**Who sees what.** Anyone signed in can pay their own requests and see `/account/payments`. The `Treasurer` role (and `Administrator`) has `payments:read`, `payments:refund` and `payments:manage`, which unlock `/admin/payments`, refunds, and cancelling anyone's monthly payment.

```powershell
dotnet test src\Backend\Modules\Payments\test\SilverbridgeWeb.Modules.Payments.UnitTests
dotnet test src\Backend\Modules\Payments\test\SilverbridgeWeb.Modules.Payments.IntegrationTests
dotnet test src\Backend\Modules\Payments\test\SilverbridgeWeb.Modules.Payments.ArchitectureTests
```

### Common Projects

| Project                 | Contents                                               |
| ----------------------- | ------------------------------------------------------ |
| `Common.Domain`         | `Result`, `Error`, `Entity`, `DomainEvent`             |
| `Common.Application`    | `ICommand`, `IQuery`, handlers, `ISender`, `IEventBus` |
| `Common.Infrastructure` | Auth, caching, outbox/inbox, `EventBus` implementation |
| `Common.Presentation`   | `IEndpoint`, endpoint registration helpers             |

## Project Structure

```
src/
  Aspire/
    SilverbridgeWeb.AppHost/        # Aspire orchestration host
    SilverbridgeWeb.ServiceDefaults/ # Shared Aspire service defaults
  Backend/
    API/SilverbridgeWeb.Api/        # API entry point
    Common/                         # Shared Common.* projects
    Modules/                        # Feature modules
  Frontend/
    SilverbridgeWeb.WebUI/          # Blazor WebUI
    test/                           # Component and browser UI tests
test/
  SilverbridgeWeb.ArchitectureTests/ # Global architecture rules
```

## Deployment

The app is deployed to **Azure Container Apps** using the Aspire CLI:

```bash
aspire deploy --apphost ./src/Aspire/SilverbridgeWeb.AppHost/SilverbridgeWeb.AppHost.csproj
```

The production GitHub Actions workflow deploys on pushes to `main` and can also be started manually. It authenticates to Azure with OIDC and supplies deployment settings and secrets to `aspire deploy`.

The WebUI custom domain (`silverbridgeharps.club`) and its existing Container Apps environment certificate (`silverbridgeharps.club-silverbr-260913213917`) are configured on the WebUI resource in the AppHost. Aspire reapplies this binding on deployment. The certificate must already exist in the target Container Apps environment, and the domain's DNS records and ownership validation must remain configured in Azure.

## Key Conventions

- **IDs**: ULID stored as `Guid` — `Ulid.NewUlid().ToGuid()`
- **Namespaces**: match folder structure — `SilverbridgeWeb.Modules.{Module}.{Layer}.{Feature}`
- **Warnings as errors**: all projects — fix warnings before committing
- **Central Package Management**: all NuGet versions in `Directory.Packages.props`
- **No cross-module project references**: use integration events instead
