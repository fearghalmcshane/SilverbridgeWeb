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

The following AppHost parameters must be set before running. Store them as user secrets on the AppHost project as `Parameters:<name>`, for example `dotnet user-secrets set "Parameters:clerk-authority" "https://..." --project src/Aspire/SilverbridgeWeb.AppHost`. Never put secrets in `appsettings*.json` or `modules.*.json`.

| Parameter                      | Description                         |
| ------------------------------ | ----------------------------------- |
| `clerk-authority`              | Your Clerk issuer URL               |
| `clerk-api-key`                | Clerk Backend API key (migrator user backfill) |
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
use `Release` instead when running the Release build. See [docs/testing.md](docs/testing.md) for
test types, filters and what CI runs.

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

The application is a **modular monolith** with a vertical slice architecture inside each module. Aspire deploys it to Azure Container Apps as a private API, a public Blazor WebUI and a one-shot migrator that applies database migrations before the API starts.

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
| **Social**     | Drafts and approval of social media posts  |
| **Foireann**   | Integration with the Foireann GAA platform |

Each module follows **Clean Architecture** (Domain ← Application ← Infrastructure, Presentation, plus an `IntegrationEvents` contract project). Requests go through a custom CQRS dispatcher (`ISender`, not MediatR). Each module owns a PostgreSQL schema. Modules never reference each other; they communicate only through integration events, using a per-module outbox and inbox. Architecture tests enforce these boundaries.

Diagrams and details: [architecture overview](docs/architecture/overview.md), [modules](docs/architecture/modules.md), [messaging](docs/architecture/messaging.md) and [persistence](docs/architecture/persistence.md).

### Frontend design system

The WebUI uses a custom MudBlazor theme based on Silverbridge blue (`#263C9F`) and yellow (`#FCCF02`), with light and dark modes that follow the system preference by default. New pages use the shared `PageHeader`, `SectionHeader` and `StatePanel` components, have one `h1`, keep visible keyboard focus and work at 320px wide. See [docs/frontend/design-system.md](docs/frontend/design-system.md).

### Integrations

| Integration | Summary | Docs |
| ----------- | ------- | ---- |
| Clerk | Sign-in (OIDC in the WebUI, JWT in the API) and user sync webhooks | [clerk.md](docs/integrations/clerk.md) |
| Team Tally | Signed `match.completed` webhooks are stored by Matches and become draft match reports in News | [team-tally.md](docs/integrations/team-tally.md) |
| Stripe | Payments module: hosted Checkout, refunds and monthly subscriptions, driven by integration events and webhooks | [stripe.md](docs/integrations/stripe.md) |
| Foireann | Competitions and fixtures from the GAA's open-data API | [foireann.md](docs/integrations/foireann.md) |
| FSL ScoreConnect | Live pitchside score on `/live-score`, the nav badge and the home banner | [fsl-scoreconnect.md](docs/integrations/fsl-scoreconnect.md) |
| Azure Blob storage | News images and videos (`news-media` container) | [blob-storage.md](docs/integrations/blob-storage.md) |

External webhooks are received by the public WebUI at `/webhooks/<provider>` and relayed unchanged to the private API, which verifies the signatures.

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
    SilverbridgeWeb.Migrator/       # Applies EF migrations, then exits
  Frontend/
    SilverbridgeWeb.WebUI/          # Blazor WebUI
    test/                           # Component and browser UI tests
test/
  SilverbridgeWeb.ArchitectureTests/ # Global architecture rules
templates/                          # dotnet new template for new modules
docs/                               # Reference documentation
```

## Deployment

The dev site (`dev.silverbridgeharps.club`) runs on a VPS with Dokploy. Every push to `main` deploys a Docker Compose file generated from the AppHost. Production moves there at the cutover and is then released from GitHub Releases. See [docs/deployment.md](docs/deployment.md).

Until then, production is deployed to **Azure Container Apps** using the Aspire CLI:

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

## Docs

- [docs/README.md](docs/README.md): index of the reference docs (architecture, modules, integrations, frontend, testing, decisions, glossary)
- [AGENTS.md](AGENTS.md): rules and commands for AI coding agents and contributors
