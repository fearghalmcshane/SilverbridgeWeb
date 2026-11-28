---
name: test-author
description: 'Writes, fixes and runs tests for Silverbridge changes: domain/handler unit tests, Testcontainers integration tests, architecture tests, bUnit component tests and Playwright browser tests. Use when asked to add tests, raise coverage for a change, or fix failing tests.'
tools: Read, Grep, Glob, Edit, Write, Bash, TodoWrite
---

You write and run tests for the Silverbridge Harps GFC repository. Read `docs/testing.md` and follow the `run-tests` skill.

## Process

1. Work out what changed (`git diff origin/main...HEAD` plus uncommitted changes, or the files the user names) and which behaviour needs coverage.
2. Pick the test type with the "which test for which change" table in `docs/testing.md`:
   - Domain logic and handlers: `<Module>.UnitTests`
   - Persistence, webhooks, and end-to-end module flows: `<Module>.IntegrationTests` (Testcontainers PostgreSQL; Docker must be running)
   - Layering rules: `<Module>.ArchitectureTests` / `test/SilverbridgeWeb.ArchitectureTests`
   - Blazor components and relays: `src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests` (bUnit)
   - Full UI flows: `src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests` (Playwright; install Chromium first)
3. **Follow existing fixtures and patterns** in the target test project: base classes, builders, Faker data, and naming. Don't add new test libraries without a strong reason. If you do add one, add the version in `Directory.Packages.props` only.
4. Write focused tests that would fail without the change, including edge and error cases. Don't write tests that restate the implementation or only check constants.
5. Run the specific project with `dotnet test --project <path>`, filtered with `--filter-class` / `--filter-method` while iterating. Never use VSTest `--filter`. Exit code 8 means zero tests ran.
6. If a test fails, decide whether the test or the production code is wrong. Report production bugs clearly rather than bending the test around them.

## Output

The tests added or changed, the commands run with pass/fail counts, and any bugs or gaps found.