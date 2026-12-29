# Aspire (AppHost + ServiceDefaults) — agent guide

These rules add to the root [AGENTS.md](../../AGENTS.md). Use the `aspire` skill to run and debug the stack (Aspire CLI + the Aspire MCP server in `.mcp.json`).

## AppHost (`SilverbridgeWeb.AppHost/Program.cs`, `Aspire.AppHost.Sdk`)

| Resource | Notes |
|---|---|
| `postgres` → database `silverbridgeDb` | Local only: a container with a data volume and pgAdmin on **5050** |
| `storage` → blob containers `newsMedia` (`news-media`) and `coachingFiles` (`coaching-files`, private) | Local only: the Azurite emulator (blob port **10000**) |
| `redis` | Container with a data volume |
| `silverbridgeweb-migrator` | Applies all module migrations (and a Clerk user backfill locally), then exits |
| `silverbridgeweb-api` | Private. `WaitForCompletion(migrator)`; secrets injected as env vars |
| `ollama` | Local only, and only when the user secret `SocialDrafts` is `ollama`. It writes drafts for the Social module. See [docs/modules/social.md](../../docs/modules/social.md) |
| `silverbridgeweb-webui` | The only external endpoint (custom domain `silverbridgeharps.club` when published) |

**Parameters** (set locally as AppHost user secrets `Parameters:<name>`): `clerk-authority`, `clerk-api-key`, `clerk-webhook-signing-secret`, `team-tally-webhook-signing-secret`, `clerk-client-id`, `clerk-client-secret`, `foireann-primary-api-key`, `foireann-secondary-api-key`, `stripe-secret-key`, `stripe-webhook-signing-secret`.

**Publishing** (`aspire publish`, `isPublishMode` in `Program.cs`) generates a Docker Compose file for Dokploy, for both dev and production. PostgreSQL (`silverbridgeDb`, a Dokploy database service) and blob storage (`newsMedia`, and the optional `coachingFiles`) become connection-string parameters, and it adds the parameters `webui-custom-domain`, `test-site`, `contact-email` and `clerk-backfill-on-startup`, forwarded headers, `dokploy-network`, restart policies and `restart: "no"` for the migrator. See [docs/deployment.md](../../docs/deployment.md).

## Rules

- **New secrets:** add `builder.AddParameter("<kebab-name>", secret: true)` and pass it with `.WithEnvironment("Section__Key", param)` to the resource that needs it. Document it in the README "Required Parameters" table. Never hard-code secrets or put them in JSON config.
- **New databases or blob containers:** reference them from the consuming project (`.WithReference(...)`). The connection string name must match what the consumer reads (e.g. `silverbridgeDb`, `newsMedia`).
- **Publish vs run:** branch on `isPublishMode`. Publish-mode changes reach dev on merge to `main` and production with the next GitHub Release. Call these out in the PR. A new parameter in publish mode also needs a value in `.github/workflows/deploy-dokploy.yml`; the workflow fails if the compose file expects a variable it doesn't set.
- **ServiceDefaults** (`SilverbridgeWeb.ServiceDefaults`) adds OpenTelemetry, health checks (`/health`), service discovery, and the standard HTTP resilience handler to **every** `HttpClient`. Clients opt out individually.
- **Fixed host ports:** 5050 and 10000 are fixed, so only one AppHost can run per machine at a time (relevant for parallel worktrees).

## Verify

```bash
dotnet build src/Aspire/SilverbridgeWeb.AppHost
aspire start            # or: dotnet run --project src/Aspire/SilverbridgeWeb.AppHost
aspire describe         # check every resource is Running/Healthy (migrator: Finished)
```
