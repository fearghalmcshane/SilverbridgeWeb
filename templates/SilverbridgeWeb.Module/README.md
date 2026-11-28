# SilverbridgeWeb.Module template

`dotnet new` template that scaffolds a complete backend module for the SilverbridgeWeb modular monolith:
Domain, Application, Infrastructure, Presentation and IntegrationEvents projects, outbox/inbox plumbing,
a per-module ArchitectureTests project, and the `modules.<name>.json` configuration files.

It mirrors the conventions of the existing modules (closest reference: `src/Backend/Modules/News`).
A minimal `Sample` aggregate (create command + get query + domain event → integration event) is included so the
scaffold compiles and the architecture tests have something to check. Rename or replace it with your real aggregate.

```powershell
dotnet new install .\templates\SilverbridgeWeb.Module --force
dotnet new sbw-module -n <ModuleName> -o src\Backend\Modules\<ModuleName>
```

- `-n` must be PascalCase (e.g. `Teams`). It replaces `ModuleTemplate` in folder, file, project, namespace and type names.
- The lower-case form (`moduleNameLower`, e.g. `teams`) replaces `moduletemplate` in the PostgreSQL schema, SQL,
  configuration file names/keys, permission codes and route prefixes.
- No EF migration is included; create one after wiring the module.
- `config/` holds `modules.<name>.json` / `modules.<name>.Development.json`; move them into
  `src/Backend/API/SilverbridgeWeb.Api/`.

This folder is not part of `SilverbridgeWeb.slnx` and is never built by the repository build.

The full, step-by-step procedure (every composition root to update, migration and verification) is the
`add-module` skill: `.claude/skills/add-module/SKILL.md`.
