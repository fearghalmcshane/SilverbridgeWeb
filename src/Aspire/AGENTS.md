# Aspire (AppHost + ServiceDefaults) — agent guide

These rules add to the root [AGENTS.md](../../AGENTS.md). Use the `aspire` skill to run and debug the stack (Aspire CLI + the Aspire MCP server in `.mcp.json`).

## AppHost (`SilverbridgeWeb.AppHost/Program.cs`, `Aspire.AppHost.Sdk`)

| Resource | Notes |
|---|---|
| `postgres` → database `silverbridgeDb` | Azure PostgreSQL Flexible Server; runs as a container locally with a data volume and pgAdmin on **5050** |
| `storage` → blob container `newsMedia` (`news-media`) | Azurite emulator locally (blob port **10000**); blob-level anonymous read configured in Bicep |
| `redis` | Container with a data volume |
| `silverbridgeweb-migrator` | Applies all module migrations (and a Clerk user backfill locally), then exits |
| `silverbridgeweb-api` | Private. `WaitForCompletion(migrator)`; secrets injected as env vars |
| `silverbridgeweb-webui` | The only external endpoint (custom domain `silverbridgeharps.club` when published) |

**Parameters** (set locally as AppHost user secrets `Parameters:<name>`): `clerk-authority`, `clerk-api-key`, `clerk-webhook-signing-secret`, `team-tally-webhook-signing-secret`, `clerk-client-id`, `clerk-client-secret`, `foireann-primary-api-key`, `foireann-secondary-api-key`, `stripe-secret-key`, `stripe-webhook-signing-secret`. `PostgresPassword` is needed in publish mode only.

## Rules

- **New secrets:** add `builder.AddParameter("<kebab-name>", secret: true)` and pass it with `.WithEnvironment("Section__Key", param)` to the resource that needs it. Document it in the README "Required Parameters" table. Never hard-code secrets or put them in JSON config.
- **New databases or blob containers:** reference them from the consuming project (`.WithReference(...)`). The connection string name must match what the consumer reads (e.g. `silverbridgeDb`, `newsMedia`).
- **Publish vs run:** branch on `builder.ExecutionContext.IsPublishMode`. Production deploys via `aspire deploy` on pushes to `main` (`.github/workflows/deploy-production.yml`), so publish-mode changes affect production infrastructure. Call these out in the PR.
- **ServiceDefaults** (`SilverbridgeWeb.ServiceDefaults`) adds OpenTelemetry, health checks (`/health`), service discovery, and the standard HTTP resilience handler to **every** `HttpClient`. Clients opt out individually.
- **Fixed host ports:** 5050 and 10000 are fixed, so only one AppHost can run per machine at a time (relevant for parallel worktrees).

## Verify

```bash
dotnet build src/Aspire/SilverbridgeWeb.AppHost
aspire start            # or: dotnet run --project src/Aspire/SilverbridgeWeb.AppHost
aspire describe         # check every resource is Running/Healthy (migrator: Finished)
```
