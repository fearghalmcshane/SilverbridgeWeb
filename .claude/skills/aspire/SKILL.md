---
name: aspire
description: "Runs, inspects and debugs this repo's local stack with the Aspire CLI and the Aspire MCP server — AppHost at src/Aspire/SilverbridgeWeb.AppHost (PostgreSQL + pgAdmin, Azurite blob storage, Redis, migrator, API, WebUI) and its user-secret parameters (Clerk, Team Tally, Foireann, Stripe, Social AI). USE FOR: aspire start, aspire stop, start the app locally, aspire describe, view aspire logs/traces, debug a resource that won't start, set AppHost parameters/secrets, add an Aspire resource or integration, update the AppHost, open the dashboard or pgAdmin. DO NOT USE FOR: deployment (CI does it, see docs/deployment.md), running tests (use run-tests), non-Aspire tooling."
---

# Aspire (local stack for SilverbridgeWeb)

The AppHost is a **csproj AppHost** — `src/Aspire/SilverbridgeWeb.AppHost/SilverbridgeWeb.AppHost.csproj` using
`Aspire.AppHost.Sdk` (version in that csproj) — with all resources defined in `src/Aspire/SilverbridgeWeb.AppHost/Program.cs`
(not `apphost.cs`/`apphost.ts`). Shared service defaults (OpenTelemetry, health checks, service discovery, resilience) are
in `src/Aspire/SilverbridgeWeb.ServiceDefaults`. Docker must be running.

## Resources

| Resource | What it is | Notes |
|---|---|---|
| `postgres` | Azure PostgreSQL Flexible Server, run locally as a container with a data volume | pgAdmin on **http://localhost:5050** (fixed host port) |
| `silverbridgeDb` | the single database; every module has its own schema in it | connection string `ConnectionStrings:silverbridgeDb` |
| `storage` | Azure Storage, run locally as the Azurite emulator with a data volume | blob endpoint on fixed host port **10000** |
| `newsMedia` | blob container `news-media` (news images, anonymous blob read in Azure) | API client registered with `AddAzureBlobContainerClient("newsMedia")` |
| `redis` | Redis with a data volume | distributed cache |
| `silverbridgeweb-migrator` | `src/Backend/SilverbridgeWeb.Migrator` — applies every module's EF migrations, backfills Clerk users, then **exits** | a "Finished" state is success |
| `silverbridgeweb-api` | `src/Backend/API/SilverbridgeWeb.Api` — private; waits for redis and for the migrator to complete | `/health`; OpenAPI + Scalar in Development |
| `ollama` | local AI model that drafts social posts | only when the user secret `SocialDrafts` is `ollama`; the first start downloads about 3 GB (see `docs/modules/social.md`) |
| `silverbridgeweb-webui` | `src/Frontend/SilverbridgeWeb.WebUI` — the only external endpoint; calls the API via `https+http://silverbridgeweb-api/` | `/health`; webhook relays at `/webhooks/*` |

Because pgAdmin (5050) and Azurite blob (10000) use fixed host ports, **run only one AppHost at a time** (e.g. across git worktrees).

## Parameters (secrets)

Set once per machine as user secrets on the AppHost (keyed by its `UserSecretsId`, so all worktrees share them):

```bash
dotnet user-secrets set "Parameters:clerk-authority" "<value>" --project src/Aspire/SilverbridgeWeb.AppHost
```

| Parameter | Secret | Injected as |
|---|---|---|
| `clerk-authority` | no | `Clerk__Authority` (migrator, API, WebUI) |
| `clerk-api-key` | yes | `Clerk__ApiKey` (migrator backfill) |
| `clerk-webhook-signing-secret` | yes | `Clerk__WebhookSigningSecret` (API) |
| `clerk-client-id` | no | `Clerk__ClientId` (WebUI OIDC) |
| `clerk-client-secret` | yes | `Clerk__ClientSecret` (WebUI OIDC) |
| `team-tally-webhook-signing-secret` | yes | `TeamTally__WebhookSigningSecret` (API) |
| `foireann-primary-api-key` | yes | `Foireann__PrimaryApiKey` (API) |
| `foireann-secondary-api-key` | yes | `Foireann__SecondaryApiKey` (API) |
| `stripe-secret-key` | yes | `Payments__Stripe__SecretKey` (API) |
| `stripe-webhook-signing-secret` | yes | `Payments__Stripe__WebhookSigningSecret` (API) |
| `social-ai-api-key` | yes | `Social__Drafting__ApiKey` (API); locally only when `SocialDrafts` is `openai` |
| `social-ai-model` | no | `Social__Drafting__Model` (API); locally only when `SocialDrafts` is `openai` |

`webui-custom-domain` / `webui-custom-domain-certificate` have defaults; `PostgresUser`/`PostgresPassword` exist only in
publish mode. Missing parameters make the AppHost prompt for values in the dashboard. Never put these values in
`appsettings*.json` or `modules.*.json`. A new parameter needs `builder.AddParameter("name", secret: true)` plus
`.WithEnvironment("Section__Key", parameter)` on the consuming project, a local user secret, and a value in both deploy workflows:

- **Dokploy** (`.github/workflows/deploy-dokploy.yml`, dev now and production after the cutover): add `NAME: ${{ secrets.ASPIRE_NAME }}` to the
  "Write the .env file" step's `env:` and add `NAME` to its list of required names. The deploy fails if the compose file expects a variable that isn't set.
- **Azure** (`.github/workflows/deploy-production.yml`, production until the cutover): add a `Parameters__<name>` entry.

The user creates the GitHub secrets. See `docs/deployment.md`.

## CLI reference

| Task | Command |
|---|---|
| Start the stack in the background | `aspire start` (re-running restarts it) |
| Stop it | `aspire stop` |
| Wait for a resource | `aspire wait silverbridgeweb-api` (`--status healthy\|up\|down`, `--timeout <s>`) |
| Resource status, URLs, health | `aspire describe` (add `--format Json` for details/commands) |
| Running AppHosts | `aspire ps` |
| Console logs | `aspire logs <resource>` (`-f` follow, `-n 200` tail, `--search <text>`) |
| Structured logs / traces | `aspire otel logs <resource>`, `aspire otel traces <resource>`, `aspire otel logs --trace-id <id>` |
| Start/stop/restart one resource | `aspire resource <resource> start\|stop\|restart` |
| Rebuild one .NET project resource | `aspire resource <resource> rebuild` (if listed by `aspire describe --format Json`) |
| Add a hosting integration | `aspire add` (versions go in `Directory.Packages.props`, not the csproj) |
| Update Aspire packages | `aspire update` |
| Docs | `aspire docs search <query>`, `aspire docs get <slug>` |
| Diagnose environment | `aspire doctor` |
| Resource MCP tools | `aspire mcp tools`, `aspire mcp call <resource> <tool> --input <json>` |

Pass `--apphost src/Aspire/SilverbridgeWeb.AppHost/SilverbridgeWeb.AppHost.csproj` if the CLI can't find the AppHost.
`dotnet run --project src/Aspire/SilverbridgeWeb.AppHost` also works (foreground).

## Aspire MCP server

`.mcp.json` registers `aspire agent mcp` (enabled for Claude Code in `.claude/settings.json`). With the stack running it
exposes tools to list AppHosts/resources, read console and structured logs, list traces, wait for resources, execute
resource commands and search Aspire docs — prefer them over scraping CLI output when available.

## Workflows

**Start and check**

```bash
aspire start
aspire wait silverbridgeweb-webui
aspire describe
```

The migrator should end as finished/exited successfully; the API only starts after it. If the API never starts, read
`aspire logs silverbridgeweb-migrator` first (failed migration, missing Clerk parameter, Postgres not ready).

**Apply code changes**

| What changed | Action |
|---|---|
| `src/Aspire/SilverbridgeWeb.AppHost/Program.cs` or AppHost packages | `aspire start` (full restart) |
| API / WebUI / Migrator code | `aspire resource <name> rebuild`, or `aspire start` |
| New EF migration | restart so the migrator runs again: `aspire start` |

**Debug a failure**: `aspire describe` → `aspire logs <resource>` → `aspire otel logs <resource>` → `aspire otel traces <resource>`.
Inspect data in pgAdmin (http://localhost:5050): schemas per module, `outbox_messages` / `inbox_messages` for event flow.

## Important rules

- Don't use `aspire start --isolated` here: it isolates user secrets, so none of the parameters above are available.
- Don't run two AppHosts at once (fixed ports 5050 and 10000).
- Never run `aspire deploy` locally — CI deploys the dev site and production (see `docs/deployment.md`). It is denied in `.claude/settings.json`.
- Never install the Aspire workload — it is obsolete; the SDK comes from `Aspire.AppHost.Sdk`.
- Data volumes persist Postgres/Azurite/Redis data between runs; to start clean, stop the app and remove the volumes with Docker.
- Prefer `aspire docs search` / https://aspire.dev for Aspire API questions over reading NuGet caches.
