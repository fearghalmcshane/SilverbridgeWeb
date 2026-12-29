# Testing

All test projects use **xUnit v3**. `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`, so `dotnet test` runs in **Microsoft Testing Platform (MTP)** mode.

## MTP rules (read this first)

- Select a project with **`--project <path>`**. Run from the repo root.
- Use xUnit MTP filter options, **not** VSTest `--filter` expressions:
  - `--filter-class "*StatePanelTests"`: one class (wildcards allowed)
  - `--filter-method "*RendersTitle*"`: one test
  - `--filter-namespace` / `--filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*"`
  - `--filter-trait` / `--filter-not-trait`
- **Exit code 8** means a test project ran zero tests. When filtering across the whole solution, add `--ignore-exit-code 8`.
- Integration tests use **Testcontainers** (`postgres:16-alpine`). **Docker must be running**.
- Browser tests need Playwright **Chromium** installed once per build output (see below).

```bash
dotnet test                                                    # whole solution
dotnet test --filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*" --ignore-exit-code 8   # what CI runs first
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests --filter-class "*StatePanelTests"
```

## Test projects

| Project | Kind | Notes |
|---|---|---|
| [test/SilverbridgeWeb.ArchitectureTests](../test/SilverbridgeWeb.ArchitectureTests) | NetArchTest (global) | `Layers/ModuleTests.cs`: each module (Users, Events, Ticketing, Attendance, News, Matches, Payments, Social, Coaching) must not depend on another module except through `*.IntegrationEvents`. Bookings and Foireann must not depend on the Matches implementation. Namespaces are listed in `Abstractions/BaseTest.cs`. |
| `src/Backend/Modules/<M>/test/SilverbridgeWeb.Modules.<M>.ArchitectureTests` | NetArchTest (per module) | Exists for Attendance, Coaching, Events, Matches, News, Payments, Social, Ticketing and Users. Checks layer direction and conventions: commands, queries, handlers, validators and domain events are sealed and correctly suffixed; handlers and validators are not public; entities have only private constructors. |
| `...Coaching.UnitTests`, `...Matches.UnitTests`, `...News.UnitTests`, `...Payments.UnitTests`, `...Social.UnitTests` | Unit | Validators, handlers, parsers, signature verifiers, domain models. Handlers are tested with small hand-written fakes (`Fake…Repository`, `FakeUnitOfWork`, fixed `IDateTimeProvider`), not a mocking library. Access to `internal` types comes from `InternalsVisibleTo` in the module's `AssemblyInfo.cs`. |
| `...Coaching.IntegrationTests`, `...Matches.IntegrationTests`, `...News.IntegrationTests`, `...Payments.IntegrationTests`, `...Social.IntegrationTests`, `...Users.IntegrationTests` | Integration (PostgreSQL via Testcontainers) | Each test starts a real `WebApplication` on `http://127.0.0.1:0` with only that module (`AddApplication([...])` + `Add<M>Module`), in-memory config for the connection string and secrets, a recording `IEventBus`, and `MigrateAsync()` on the module DbContext. Coaching, Payments, Social and Users share one host per class via `IClassFixture<…Host>` (`IAsyncLifetime`). Payments fakes only the outbound Stripe calls, and runs background jobs on demand. Matches and News start a container per test. |
| [src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests](../src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests) | bUnit + plain unit | Components (`SharedHeaderTests`, `StatePanelTests`, `LiveScoreTests`) use a `BunitContext` field. Also covers the webhook relays (`ClerkWebhookRelayTests`, `TeamTallyWebhookRelayTests`, `StripeWebhookRelayTests`), `ThemePreferenceResolverTests`, `MoneyTests`, `ClubDocumentTests` and `AppAssetReferencesTests`. |
| [src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests](../src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests) | Playwright (`Microsoft.Playwright.Xunit.v3`, `PageTest`) | Runs against a **static harness**, not the full app. `HarnessFixture` hosts `Harness/index.html` plus the real `themeBootstrap.js` / `themePreference.js` (linked from the WebUI). `Harness/drill-board.html` does the same for `drillBoard.js`. The tests cover drawing and playing a drill, theme preference persistence, the skip link and no horizontal overflow on a mobile viewport. |

Assertions: architecture, component and browser tests reference FluentAssertions. Unit and integration tests use xUnit `Assert`.

Bookings and Foireann have no test projects of their own.

## Playwright setup

Build first, then install Chromium for that build configuration:

```powershell
dotnet build
pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Debug/net11.0/playwright.ps1 install chromium
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests
```

Use `bin/Release/net11.0/playwright.ps1` after a Release build. CI adds `--with-deps` on Linux.

## What CI runs

[.github/workflows/ci.yml](../.github/workflows/ci.yml), on pull requests to `main` (ubuntu-latest, .NET `11.x.x`):

1. `dotnet restore`
2. `dotnet build --no-restore --configuration Release`
3. `dotnet test --no-build --configuration Release --verbosity normal --filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*" --ignore-exit-code 8` (includes the Docker-backed integration tests)
4. `pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Release/net11.0/playwright.ps1 install --with-deps chromium`
5. `dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/SilverbridgeWeb.WebUI.BrowserTests.csproj --no-build --configuration Release --verbosity normal`

## Which test for which change

| Change | Write / run |
|---|---|
| Domain entity or value logic | Unit test in `<M>.UnitTests` (create the project from the module template if the module has none) |
| Command/query handler or validator | Unit test with hand-written fakes; validator tests call `Validate` directly |
| New endpoint, EF mapping, migration, raw SQL, outbox/inbox behaviour | Integration test in `<M>.IntegrationTests` (Docker) |
| Webhook endpoint or signature verification | Unit tests for verifier/parser, plus an integration test through the real HTTP pipeline |
| Integration event publish/consume | Integration test that publishes through the consumer and runs the inbox (see `MatchCompletedInboxPostgreSqlTests`), and update the [event map](architecture/messaging.md#cross-module-event-map) |
| New project reference or cross-module dependency | `dotnet test --project test/SilverbridgeWeb.ArchitectureTests` plus the module's ArchitectureTests |
| New module | Add it to the global architecture tests and create its own ArchitectureTests (see [modules.md](architecture/modules.md#adding-a-module-composition-roots)) |
| Blazor component or page | bUnit test in WebUI.ComponentTests |
| WebUI webhook relay | Relay test in WebUI.ComponentTests (`*WebhookRelayTests`) |
| Theme bootstrap/preference JS, skip link, responsive shell | WebUI.BrowserTests (Playwright) |
| Docs only | Nothing to run |

## Definition of done

`dotnet build` is warning-free, the global architecture tests pass, and the tests for every project you touched pass. See [AGENTS.md](../AGENTS.md#definition-of-done).
