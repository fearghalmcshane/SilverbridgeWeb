# 0006: A separate migrator applies migrations

**Status:** Accepted (introduced in PR #211, July 2026)

## Context

Each module has its own DbContext and migrations ([ADR 0004](0004-schema-per-module.md)). Applying migrations inside the API on startup would run them on every replica and every restart, mix schema changes with serving traffic, and could let the API start against a half-migrated database. *(Inferred; PR #211 is titled "add database migration infrastructure aspire migrator project" without further rationale.)*

## Decision

A dedicated worker project, [SilverbridgeWeb.Migrator](../../src/Backend/SilverbridgeWeb.Migrator), runs as the Aspire resource `silverbridgeweb-migrator`:

- `MigratorWorker` calls `Database.MigrateAsync()` for every module DbContext in turn (inside the execution strategy), then runs the Clerk user backfill (enabled only in run mode via `Clerk__BackfillOnStartup`), then stops the host.
- The AppHost makes the API `WaitForCompletion(migrator)`, so the API starts only after migrations succeed. **The API never migrates.**

## Consequences

- A failed migration stops the deployment before the API starts.
- Every new DbContext must be registered in the migrator's `Program.cs` and added to `MigratorWorker`, or its migrations never run.
- The migrator also hosts one-off startup data tasks (the Clerk backfill), so it references the Users module.
- Integration tests call `MigrateAsync()` on the module DbContext themselves, because they don't run the migrator.
