---
name: run-tests
description: Chooses and runs the right tests for a change in this repo — maps the files you touched to architecture, unit, integration (Testcontainers/Docker), bUnit component and Playwright browser test projects, and runs them with the correct Microsoft Testing Platform syntax (dotnet test --project, --filter-class/--filter-method/--filter-not-namespace, --ignore-exit-code 8). Use when asked to "run the tests", "test my change", "which tests should I run", "run a single test", "why does dotnet test fail", "reproduce CI", or before declaring a task done.
---

# Run the right tests

`global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`, so `dotnet test` runs in **MTP mode**: pass
projects with `--project <path>` (a directory or `.csproj`), and filter with xUnit v3's MTP options. All test projects
use xUnit v3; FluentAssertions where present; no mocking library.

## 1. Pick the projects

| You changed | Run |
|---|---|
| Anything (always) | `dotnet build` — analyzers and style rules are errors, so the build is the first test |
| Project references, a new module, cross-module code, `*.IntegrationEvents` | `test/SilverbridgeWeb.ArchitectureTests` (module isolation) |
| Any code in module `<M>` | `src/Backend/Modules/<M>/test/SilverbridgeWeb.Modules.<M>.ArchitectureTests` (exists for Attendance, Coaching, Events, Matches, News, Payments, Social, Ticketing, Users) |
| Domain logic, handlers, validators in Coaching / Matches / News / Payments / Social | `.../<M>/test/SilverbridgeWeb.Modules.<M>.UnitTests` |
| EF mappings, migrations, repositories, outbox/inbox, webhooks in Coaching / Matches / News / Payments / Social / Users | `.../<M>/test/SilverbridgeWeb.Modules.<M>.IntegrationTests` (**Docker required**) |
| `src/Backend/Common/**` | `test/SilverbridgeWeb.ArchitectureTests` + every module's tests (run the CI command below) |
| WebUI components, pages, services, webhook relays, `ClubTime`, `Money` | `src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests` (bUnit) |
| `wwwroot/js/theme*.js`, `wwwroot/js/drillBoard.js`, harness, layout CSS | `src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests` (Playwright) |
| Team Tally relay ↔ Matches webhook | also `Matches.IntegrationTests` (it hosts the real `TeamTallyWebhookRelay`) |
| AppHost (`src/Aspire/**`) | no tests — `dotnet build`, then `aspire start` and `aspire describe` (see the `aspire` skill) |

Bookings, Foireann and the API/Migrator hosts have no test projects.

## 2. Run them

```bash
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests
# one class / one method (fully-qualified names; '*' wildcard allowed at start and/or end):
dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests --filter-class "*CreateMatchReportFromCompletionCommandHandlerTests"
dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests --filter-method "*Handle_DoesNothing_WhenReportAlreadyExistsForSourceMatch"
# list tests without running:
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests --list-tests
```

Other xUnit MTP filters: `--filter-namespace`, `--filter-not-class`, `--filter-not-namespace`, `--filter-trait "name=value"`,
`--filter-query`. xUnit also accepts `--filter` with *VSTest* syntax, but filter styles can't be mixed — prefer the simple
filters above. Reports: `--report-xunit-trx` (or `-html`, `-junit`) plus `--results-directory <dir>`.

**Exit code 8** means a test application ran zero tests (e.g. a filter matched nothing in that project). When running the
whole solution with a filter, add `--ignore-exit-code 8`. If a single-project run returns 8, your filter is wrong.

### Integration tests (Testcontainers)

Coaching, Matches, News, Payments, Social and Users IntegrationTests start `postgres:16-alpine` containers. Check Docker first:

```bash
docker info
dotnet test --project src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.IntegrationTests
```

Without Docker they fail at container start — that is an environment problem, not your code.

### Browser tests (Playwright)

They serve a static harness (`Harness/index.html` + the WebUI theme scripts), not the full app. Build, install Chromium
once per build output, then run:

```bash
dotnet build src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests
pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Debug/net11.0/playwright.ps1 install chromium
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests
```

(For Release use `bin/Release/net11.0/`; CI adds `install --with-deps chromium` on Linux.)

## 3. Reproduce CI

`.github/workflows/ci.yml` (PRs to `main`, ubuntu, .NET 11):

```bash
dotnet restore
dotnet build --no-restore --configuration Release
dotnet test --no-build --configuration Release --verbosity normal --filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*" --ignore-exit-code 8
pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Release/net11.0/playwright.ps1 install --with-deps chromium
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/SilverbridgeWeb.WebUI.BrowserTests.csproj --no-build --configuration Release --verbosity normal
```

The solution-wide step includes the integration tests, so it needs Docker. `--ignore-exit-code 8` is needed there because
the namespace filter leaves the BrowserTests project with zero tests.

## Reading failures

- **Build errors before any test runs** (`error CA1515`, `IDE0008`, `S1118`, ...) are analyzer/style violations — fix the code;
  don't suppress rules or add `NoWarn` (`TreatWarningsAsErrors` + `AnalysisMode=All` + SonarAnalyzer apply to every project).
- **NetArchTest failures** print `FailingTypes`: a type has a forbidden dependency (another module, wrong layer) or breaks a
  naming/visibility rule (handlers/validators must be `sealed` and non-public, names end in `Command`/`Query`/`...Handler`).
- **Testcontainers errors** (`Docker is either not running or misconfigured`) → start Docker.
- **Playwright `Executable doesn't exist`** → run the `playwright.ps1 install chromium` step for that configuration.

## Common mistakes

- `dotnet test path/to/Project.csproj` (positional) — use `--project`.
- `--filter "FullyQualifiedName~Foo"` mixed with `--filter-class` — pick one filter style; prefer `--filter-class`/`--filter-method`.
- Forgetting the `*` prefix: `--filter-class "MyTests"` doesn't match `SilverbridgeWeb.Modules.News.UnitTests.MyTests`.
- Treating exit code 8 as a pass when you meant to run tests — check the filter.
- Running `--no-build` after editing code — stale binaries.
- Skipping the global `test/SilverbridgeWeb.ArchitectureTests` after adding project references.
