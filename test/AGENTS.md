# Global architecture tests — agent guide

These rules add to the root [AGENTS.md](../AGENTS.md). For the whole testing strategy (all test projects, commands, and which test fits which change), see [docs/testing.md](../docs/testing.md) and the `run-tests` skill.

`SilverbridgeWeb.ArchitectureTests` uses **NetArchTest** to enforce **module isolation**: no module may depend on another module's Domain, Application, Infrastructure, or Presentation. Only `*.IntegrationEvents` may be shared. Per-module layer rules live in each module's `test/SilverbridgeWeb.Modules.<Module>.ArchitectureTests`.

## Rules

- **Never weaken or delete a rule to make a change pass.** Fix the dependency instead (usually by introducing an integration event).
- **Adding a module:** add it to this project's module isolation tests (see `Layers/ModuleTests.cs` and `Abstractions/BaseTest.cs`), and add a project reference if the tests load assemblies by reference. The `add-module` skill covers this.
- Tests run under Microsoft Testing Platform (xUnit v3). Filter with `--filter-class` / `--filter-method`, not `--filter`.

## Verify

```bash
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
```
