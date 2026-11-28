# 0001: Modular monolith

**Status:** Accepted

## Context

The site serves one GAA club. It covers several distinct areas (users, events and ticketing, attendance, facility bookings, news, match capture, payments, Foireann data), maintained by a very small team and hosted on Azure Container Apps. The areas have their own data and rules, but the traffic and team size don't justify running and operating separate services. *(Inferred from the codebase and deployment shape.)*

## Decision

Build a single ASP.NET Core API process ([SilverbridgeWeb.Api](../../src/Backend/API/SilverbridgeWeb.Api)) that hosts independent **modules** (`src/Backend/Modules/<Name>`), plus a separate Blazor WebUI.

- Each module is internally Clean Architecture (Domain ← Application ← Infrastructure / Presentation) with its own `IntegrationEvents` contract project.
- Modules don't reference each other, except through `*.IntegrationEvents`. They communicate asynchronously through integration events ([ADR 0005](0005-per-module-outbox-inbox-idempotency.md)).
- Each module owns its own data ([ADR 0004](0004-schema-per-module.md)).
- NetArchTest enforces the boundaries in [test/SilverbridgeWeb.ArchitectureTests](../../test/SilverbridgeWeb.ArchitectureTests) and in per-module architecture tests.

## Consequences

- There is one deployable API container and one database, which keeps operations simple.
- Module boundaries hold only if the architecture tests are kept up to date. Every new module must be added to the global `ModuleTests`.
- Cross-module workflows are eventually consistent: no cross-module transactions or synchronous calls.
- Composition roots (API `Program.cs`, migrator, solution, tests) must be updated for every new module. See [modules.md](../architecture/modules.md#adding-a-module-composition-roots).
- A module could later be extracted into its own service, because it already talks to others only through events. *(Inferred benefit; not a stated goal.)*
