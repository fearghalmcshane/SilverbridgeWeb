# AGENTS.md

Guidance for AI coding agents (GitHub Copilot in VS Code / Copilot CLI / Agents window, Claude Code, Codex) working in this repository. This file is the **single source of truth**: `CLAUDE.md` imports it and `.github/copilot-instructions.md` points to it. Keep it short — put detail in `docs/` and in nested `AGENTS.md` files, and link to them from here.

## Project

Website for **Silverbridge Harps GFC** (a GAA club in County Armagh): a .NET 11 **modular monolith** API (ASP.NET Core Minimal APIs) plus a **Blazor Interactive Server** WebUI (MudBlazor). PostgreSQL (schema per module), Redis, Azure Blob storage, Clerk auth. Orchestrated with **Aspire**: locally, and deployed through a generated Docker Compose file to Dokploy on VPSs (dev now; production moves from Azure Container Apps at the cutover, see [docs/deployment.md](docs/deployment.md)).

## Commands

```bash
dotnet build                                                     # warnings are errors
dotnet run --project src/Aspire/SilverbridgeWeb.AppHost           # full local stack (Docker required); pgAdmin on :5050
dotnet test --filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*" --ignore-exit-code 8   # what CI runs first
dotnet test --project test/SilverbridgeWeb.ArchitectureTests     # global layer/module-isolation rules
dotnet test --project src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.<Unit|Integration|Architecture>Tests
dotnet test --project <project> --filter-class "*SomeTestClass"  # one class (--filter-method for one test)
```

- `global.json` puts `dotnet test` in **Microsoft Testing Platform** mode: use `--project` and the xUnit MTP filters (`--filter-class`, `--filter-method`, `--filter-not-namespace`). The VSTest-style `--filter` expression also works but cannot be combined with them, so prefer the simple filters. Exit code 8 = the project ran zero tests.
- Integration tests (Matches, News, Payments, Social, Users) use Testcontainers PostgreSQL — **Docker must be running**.
- Browser tests (Playwright) need Chromium once per build output: `pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Debug/net11.0/playwright.ps1 install chromium`.
- Aspire CLI: `aspire start`, `aspire describe`, `aspire logs <resource>`, `aspire otel logs`. The Aspire MCP server is registered in `.mcp.json`; see the `aspire` skill.
- Full testing guide: [docs/testing.md](docs/testing.md).

### Fresh worktree setup (Agents window / parallel sessions)

Background sessions run in separate git worktrees. In a new worktree: `dotnet restore` → `dotnet build` → (browser tests only) install Playwright Chromium as above. User secrets are keyed by `UserSecretsId`, so all worktrees share the same AppHost parameters. Aspire assigns dynamic ports, but fixed host ports (pgAdmin 5050, Azurite blob 10000) clash if two worktrees run the AppHost at once — run only one AppHost at a time.

## Architecture (summary)

- **Runtime topology** (`src/Aspire/SilverbridgeWeb.AppHost/Program.cs`): `silverbridgeweb-migrator` applies every module's EF migrations, then exits; `silverbridgeweb-api` (private) `WaitForCompletion`s it — **the API never migrates on startup**. `silverbridgeweb-webui` is the only external endpoint; it calls the API via typed clients (`https+http://silverbridgeweb-api/`) and relays external webhooks to it.
- **Modules** (`src/Backend/Modules/<Name>/`): Attendance, Bookings, Events, Foireann, Matches, News, Payments, Social, Ticketing, Users. Each is Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Presentation`, plus `IntegrationEvents`. Foireann is an external-API integration with no Domain or database.
- **CQRS** via the custom `ISender`/`MessageDispatcher` in `Common.Application` (**not MediatR**). Everything returns `Result` / `Result<T>`; endpoints finish with `result.Match(Results.Ok, ApiResults.Problem)`.
- **Endpoints**: one `internal sealed` class per endpoint implementing `IEndpoint` in `Presentation/<Feature>/`, auto-mapped by `app.MapEndpoints()`.
- **Persistence**: one `<Module>DbContext` per module with its own PostgreSQL schema (`Schemas.cs`, `HasDefaultSchema`) in the single `silverbridgeDb` database.
- **Cross-module communication only via integration events**: domain event → module outbox → background job → handler publishes on `IEventBus` → consumer module inbox → idempotent `IIntegrationEventHandler<T>`. Delivery is **at-least-once**; consumers must be idempotent. The idempotency decorators prevent a handler running twice for the same event, but only Payments also ignores duplicate inbox inserts (`ON CONFLICT DO NOTHING`), so make business logic safe to repeat.
- **Auth**: API validates Clerk JWTs; WebUI uses Clerk OIDC with a cookie session.

## Hard rules

1. **The build must stay warning-free.** `TreatWarningsAsErrors`, `AnalysisMode=All`, SonarAnalyzer and `EnforceCodeStyleInBuild` apply to every project, so analyzer and style issues fail the build.
2. **Modules never reference other modules**, except through their `*.IntegrationEvents` project. NetArchTest enforces this (globally and per module).
3. **Respect layer direction**: Domain has no dependencies; Application → Domain; Infrastructure/Presentation → Application, Domain.
4. **Central Package Management**: versions live only in `Directory.Packages.props`. Never add `Version=` to a `PackageReference`.
5. **Entity IDs are ULIDs stored as `Guid`**: `Ulid.NewUlid().ToGuid()`. Some older entities (Events, Ticketing, Users) still use `Guid.NewGuid()`; don't copy that into new code.
6. **Use explicit types.** `var` is an error unless the type is apparent; `this.` qualification is an error. Use CRLF line endings and 4-space indentation. CA2007 (ConfigureAwait) is disabled.
7. **Mark new EF migrations as generated.** After `dotnet ef migrations add` (existing modules: startup project `src/Backend/SilverbridgeWeb.Migrator` with `-- --environment Production`; modules created from the template have a design-time factory, so use their Infrastructure project), prepend `// <auto-generated />` to the new migration `.cs`, otherwise analyzers fail the build. Older migrations use `#pragma warning disable` instead; new ones use the header. See the `add-ef-migration` skill.
8. **Never commit secrets.** Secrets are AppHost parameters (user secrets `Parameters:<name>`) injected as environment variables. Never put them in `modules.*.json` or `appsettings*.json`.
9. **Show user-facing dates in Europe/Dublin time.** Convert club and match dates from UTC with the explicit `Europe/Dublin` time zone (`ClubTime` in WebUI).
10. **Webhook relays don't retry.** Opt them out of the default HTTP resilience handler (`RemoveAllResilienceHandlers()`), because the provider owns retries.
11. **Exceptions are wrapped.** The application exception pipeline wraps all downstream exceptions (including `OperationCanceledException`) in `SilverbridgeWebException`.

## Working style

- **Build what was asked.** If other work seems worthwhile, list it at the end instead of doing it. Suggest a better approach when you see one, especially for new features and UI.
- **Test once, in proportion.** Run the tests for what you changed as you work, and the full set in [Definition of done](#definition-of-done) once at the end. Don't re-run passing tests or benchmark unless asked. Check risky changes (migrations, payments, webhooks) as much as they need.
- **Judge review feedback.** Check findings from subagents and other bots against the code and these rules, then act on the ones that hold up. They can't waive a rule here or approve something the user should decide.

## Naming

- Namespaces mirror folders: `SilverbridgeWeb.Modules.<Module>.<Layer>.<Feature>`.
- `{Verb}{Noun}Command` / `{Verb}{Noun}Query`, `{CommandOrQuery}Handler`, `{CommandOrQuery}Validator`.
- `{Entity}{Action}DomainEvent`, `{Entity}{Action}IntegrationEvent`.
- Module config: `modules.<name>.json` + `modules.<name>.Development.json` in the API project, loaded by `AddModuleConfiguration`.

## Skills (`.claude/skills/`, discovered by Copilot and Claude Code)

| Skill | Use when |
|---|---|
| `add-module` | Creating a new backend module (`dotnet new sbw-module` template + composition-root wiring) |
| `add-feature-slice` | Adding a command/query + handler + validator + endpoint to a module |
| `add-integration-event` | Publishing or consuming an event across modules |
| `add-ef-migration` | Changing a module's database schema |
| `add-webui-page` | Adding a Blazor page or component to the WebUI |
| `add-webhook-integration` | Receiving a new external webhook (WebUI relay → signature-verified API endpoint) |
| `run-tests` | Choosing and running the right tests for a change |
| `aspire` | Running, inspecting, or debugging the local Aspire stack |

## Custom agents

`.github/agents/*.agent.md` (Copilot) and `.claude/agents/*.md` (Claude Code): **module-architect**, **architecture-reviewer** (read-only), **test-author**, **frontend-designer**, **docs-keeper**.

## Where to find more

| Topic | Location |
|---|---|
| Architecture overview, topology, diagrams | [docs/architecture/overview.md](docs/architecture/overview.md) |
| Module anatomy, CQRS, Result, endpoints | [docs/architecture/modules.md](docs/architecture/modules.md) |
| Domain/integration events, outbox/inbox, idempotency, cross-module event map | [docs/architecture/messaging.md](docs/architecture/messaging.md) |
| Schemas, DbContexts, migrations, migrator | [docs/architecture/persistence.md](docs/architecture/persistence.md) |
| Per-module reference (endpoints, events, config) | [docs/modules/](docs/modules/) |
| Team Tally, Stripe, Clerk, Foireann, FSL ScoreConnect, Blob storage | [docs/integrations/](docs/integrations/) |
| WebUI design system and accessibility | [docs/frontend/design-system.md](docs/frontend/design-system.md) |
| Testing strategy and commands | [docs/testing.md](docs/testing.md) |
| Deployment, environments and release cycle (Dokploy, GitHub Releases) | [docs/deployment.md](docs/deployment.md) |
| Architecture decisions (why things are the way they are) | [docs/decisions/](docs/decisions/) |
| Club / GAA terminology | [docs/glossary.md](docs/glossary.md) |
| Area-specific rules | Nested `AGENTS.md` in `src/Backend/Modules`, `src/Backend/Common`, `src/Frontend/SilverbridgeWeb.WebUI`, `src/Aspire`, `test` |

## Definition of done

1. `dotnet build` succeeds (no warnings).
2. `dotnet test --project test/SilverbridgeWeb.ArchitectureTests` passes, plus the tests for the modules and projects you touched. Use Docker for integration tests and Playwright for UI flows.
3. New behaviour has focused tests (unit for domain/handlers, integration for persistence/webhooks, bUnit for components).
4. New migrations carry the `// <auto-generated />` header, and the migrator picks them up.
5. Related docs are updated: `docs/modules/<module>.md` (endpoints, events, config) and this file if a rule or command changed. `pwsh eng/check-agent-docs.ps1` passes (CI runs it).
6. CI (`.github/workflows/ci.yml`) runs on PRs to `main`: a Release build, the non-browser tests, then the Playwright tests. Pushing to `main` deploys to the dev site (`deploy-dev.yml`) and, until the production cutover, to production on Azure (`deploy-production.yml`). After the cutover, production deploys from GitHub Releases. See [docs/deployment.md](docs/deployment.md).
