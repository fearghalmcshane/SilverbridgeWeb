---
name: add-module
description: Scaffolds a new backend module (bounded context) for the SilverbridgeWeb modular monolith from the `sbw-module` dotnet new template, then wires it into every composition root (API Program.cs and csproj, modules.<name>.json config, Migrator, SilverbridgeWeb.slnx, global architecture tests, docs) and creates its initial EF Core migration. Use when asked to "add a module", "create a new module", "new bounded context", "new backend area with its own schema", or when a feature needs its own Domain/Application/Infrastructure/Presentation projects and PostgreSQL schema. Not for adding an endpoint/command/query to an existing module (use add-feature-slice), cross-module messaging (use add-integration-event) or schema changes to an existing module (use add-ef-migration).
---

# Add a backend module

The template at `templates/SilverbridgeWeb.Module` creates the projects, outbox/inbox plumbing, a minimal `Sample`
feature and a per-module ArchitectureTests project. The template does not touch anything outside the new
module folder, so you must update every composition root by hand. Follow the steps in order and complete every
checkbox. In the examples below, `<Name>` is the PascalCase module name (for example `Teams`) and `<name>` is the
lower-case form (for example `teams`).

## Prerequisites

- .NET 11 SDK, run from the repository root (PowerShell commands shown; paths work in bash with `/`).
- `dotnet-ef` tool, matching the EF Core version in `Directory.Packages.props` (`dotnet tool list -g`; install with
  `dotnet tool install -g dotnet-ef`).
- Choose `<Name>` carefully:
  - It must be PascalCase, a valid C# identifier, and unique.
  - It must **not** start with the name of an existing module. NetArchTest matches namespaces by prefix, so
    `SilverbridgeWeb.Modules.Events` would also match `SilverbridgeWeb.Modules.EventsArchive`.
  - `<name>` (lower-case) becomes the PostgreSQL schema, the config file name, the permission prefix and the route prefix.

## Step 1 — Install (or refresh) the template

```powershell
dotnet new install .\templates\SilverbridgeWeb.Module --force
```

`--force` makes the command idempotent: it reinstalls over an existing installation and picks up template edits.
Check with `dotnet new list sbw-module`.

## Step 2 — Scaffold the module

```powershell
dotnet new sbw-module -n <Name> -o src\Backend\Modules\<Name>
```

This creates the following in `src\Backend\Modules\<Name>\`:

- `SilverbridgeWeb.Modules.<Name>.{Domain,Application,Infrastructure,Presentation,IntegrationEvents}\`
- `test\SilverbridgeWeb.Modules.<Name>.ArchitectureTests\`
- `config\modules.<name>.json` and `config\modules.<name>.Development.json`

Placeholders: `ModuleTemplate` becomes `<Name>` in folders, files, projects, namespaces and types
(`<Name>Module.AddModuleTemplateModule` becomes `Add<Name>Module`, `<Name>DbContext`, `Schemas.<Name>`, `Tags.<Name>`).
`moduletemplate` becomes `<name>` in the schema, SQL, config keys and file names, permission codes and routes.

Move the configuration files into the API project and delete the `config` folder:

```powershell
Move-Item src\Backend\Modules\<Name>\config\modules.<name>*.json src\Backend\API\SilverbridgeWeb.Api\
Remove-Item src\Backend\Modules\<Name>\config
```

You don't need a csproj change for these files. The Web SDK already includes `*.json` in the API project as content,
just like the existing `modules.*.json` files.

## Step 3 — Wire every composition root

Existing lists end with Coaching. Add each new entry after the last entry in its list.

### 3.1 API — `src\Backend\API\SilverbridgeWeb.Api\Program.cs`

- [ ] Add a using with the other module usings:
  `using SilverbridgeWeb.Modules.<Name>.Infrastructure;`
- [ ] Add to the `builder.Services.AddApplication([...])` assembly list (this registers handlers and validators):
  `SilverbridgeWeb.Modules.<Name>.Application.AssemblyReference.Assembly`
- [ ] Add `"<name>"` to `builder.Configuration.AddModuleConfiguration([...])`. The value must equal the
  `<name>` in `modules.<name>.json`.
- [ ] Register the module after the other `Add*Module` calls:
  `builder.Services.Add<Name>Module(builder.Configuration);`

### 3.2 API — `src\Backend\API\SilverbridgeWeb.Api\SilverbridgeWeb.Api.csproj`

- [ ] `<ProjectReference Include="..\..\Modules\<Name>\SilverbridgeWeb.Modules.<Name>.Infrastructure\SilverbridgeWeb.Modules.<Name>.Infrastructure.csproj" />`
  (Infrastructure brings in Application, Domain, Presentation and IntegrationEvents transitively.)

### 3.3 Migrator — `src\Backend\SilverbridgeWeb.Migrator\`

The API never migrates on startup. Only the Migrator applies migrations.

- [ ] `SilverbridgeWeb.Migrator.csproj`:
  `<ProjectReference Include="..\Modules\<Name>\SilverbridgeWeb.Modules.<Name>.Infrastructure\SilverbridgeWeb.Modules.<Name>.Infrastructure.csproj" />`
- [ ] `Program.cs`: add `using SilverbridgeWeb.Modules.<Name>.Infrastructure.Database;` and, before
  `await builder.Build().RunAsync();`, add:

  ```csharp
  builder.Services.AddDbContext<<Name>DbContext>(options =>
      options
          .UseNpgsql(connectionString, npgsql =>
              npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "<name>"))
          .UseSnakeCaseNamingConvention());
  ```

- [ ] `MigratorWorker.cs`: add `using SilverbridgeWeb.Modules.<Name>.Infrastructure.Database;` and, after the last
  `MigrateAsync<...>` call in `ExecuteAsync`, add:
  `await MigrateAsync<<Name>DbContext>(stoppingToken);`

### 3.4 Solution — `SilverbridgeWeb.slnx`

- [ ] Add all six projects without their references, because the Common projects are already in the solution:

  ```powershell
  dotnet sln SilverbridgeWeb.slnx add --include-references false (Get-ChildItem -Recurse src\Backend\Modules\<Name> -Filter *.csproj).FullName
  ```

  This creates the `/src/Backend/Modules/<Name>/` and `/src/Backend/Modules/<Name>/test/` solution folders, matching
  the other modules. Without `--include-references false`, the command fails with
  `Solution folder 'src' already contains a project with the filename 'SilverbridgeWeb.Common.Application.csproj'`.

### 3.5 Global architecture tests — `test\SilverbridgeWeb.ArchitectureTests\`

The test project references the API project, so the new assemblies are already available. No csproj change is needed.

- [ ] `Abstractions\BaseTest.cs`: add, after the Coaching constant:

  ```csharp
  protected const string <Name>Namespace = "SilverbridgeWeb.Modules.<Name>";
  protected const string <Name>IntegrationEventsNamespace = "SilverbridgeWeb.Modules.<Name>.IntegrationEvents";
  ```

- [ ] `Layers\ModuleTests.cs`: in every existing `*Module_ShouldNotHaveDependencyOn_AnyOtherModule` test, add
  `<Name>Namespace` to `otherModules`. Also add `<Name>IntegrationEventsNamespace` to `integrationEventsModules`
  wherever that list names other modules' IntegrationEvents namespaces. Payments' list (`[UsersIntegrationEventsNamespace]`)
  is an explicit allow-list, so add to it only if Payments consumes your events. Social and Coaching have no such list, because they consume no events.
- [ ] `Layers\ModuleTests.cs`: add a test for the new module before `BookingsAndFoireannModules_ShouldNotDependOn_MatchesImplementation`:

  ```csharp
  [Fact]
  public void <Name>Module_ShouldNotHaveDependencyOn_AnyOtherModule()
  {
      string[] otherModules =
      [
          UsersNamespace, EventsNamespace, TicketingNamespace, AttendanceNamespace, NewsNamespace, MatchesNamespace,
          PaymentsNamespace, SocialNamespace, CoachingNamespace, "SilverbridgeWeb.Modules.Bookings", "SilverbridgeWeb.Modules.Foireann"
      ];
      string[] integrationEventsModules =
      [
          UsersIntegrationEventsNamespace, EventsIntegrationEventsNamespace, TicketingIntegrationEventsNamespace,
          AttendanceIntegrationEventsNamespace, NewsIntegrationEventsNamespace, MatchesIntegrationEventsNamespace,
          PaymentsIntegrationEventsNamespace, "SilverbridgeWeb.Modules.Bookings.IntegrationEvents"
      ];
      List<Assembly> <name>Assemblies =
      [
          Modules.<Name>.Domain.AssemblyReference.Assembly,
          Modules.<Name>.Application.AssemblyReference.Assembly,
          Modules.<Name>.Presentation.AssemblyReference.Assembly,
          typeof(Modules.<Name>.Infrastructure.<Name>Module).Assembly
      ];

      Types.InAssemblies(<name>Assemblies)
          .That()
          .DoNotHaveDependencyOnAny(integrationEventsModules)
          .Should()
          .NotHaveDependencyOnAny(otherModules)
          .GetResult()
          .ShouldBeSuccessful();
  }
  ```

  If other modules have been added since this skill was written, include their namespaces too.

### 3.6 Permissions — only if an endpoint uses `RequireAuthorization(...)`

The template's `POST <name>/samples` requires `Permissions.ModifySamples` (`"<name>:update"`). Permission codes are
claims seeded in the **Users** module. Until you seed them, the endpoint returns 403 for every user.

- [ ] `src\Backend\Modules\Users\SilverbridgeWeb.Modules.Users.Domain\Users\Permission.cs`: add
  `public static readonly Permission Modify<Name> = new("<name>:update");` (one entry per permission code).
- [ ] `src\Backend\Modules\Users\SilverbridgeWeb.Modules.Users.Infrastructure\Users\PermissionConfiguration.cs`: add the
  permission to the `permissions` `HasData(...)` list. Grant it to roles with `CreateRolePermission(Role.Administrator, Permission.Modify<Name>)`
  (and any other roles).
- [ ] Add a Users migration for the seed data (see the `add-ef-migration` skill). An example is
  `20261029161621_AddPaymentsPermissions`.

Endpoints that use `.AllowAnonymous()` (like the sample `GET`) don't need this step.

### 3.7 Optional — WebUI API client (only if the UI calls the module)

- [ ] `src\Frontend\SilverbridgeWeb.WebUI\Services\ApiClients\<Name>ApiClient.cs`:
  `internal sealed class <Name>ApiClient(HttpClient httpClient) : IApiClient` with `public string BaseEndpoint => "/<name>";`.
  Copy `BookingsApiClient.cs`.
- [ ] `src\Frontend\SilverbridgeWeb.WebUI\Program.cs`: register it next to the other clients:

  ```csharp
  builder.Services.AddHttpClient<<Name>ApiClient>(client =>
  {
      client.BaseAddress = new("https+http://silverbridgeweb-api/");
  })
  .AddHttpMessageHandler<AuthorizationHandler>();
  ```

  Pages are covered by the `add-webui-page` skill.

### 3.8 Things that need no change

- `src\Aspire\SilverbridgeWeb.AppHost`: the API and Migrator are already resources, and all modules share the
  `silverbridgeDb` database.
- `.github\workflows\ci.yml`: it builds and tests the whole solution, so the new projects run once they are in `SilverbridgeWeb.slnx`.
- `Directory.Packages.props`: the template only uses packages that are already centrally versioned.

### 3.9 Documentation

- [ ] Create `docs\modules\<name>.md` with the same sections as the existing module docs (for example
  `docs\modules\news.md`): Purpose / bounded context, Projects, Domain model, Endpoints, Commands & queries,
  Events published, Events consumed, Persistence, Configuration, External integrations, WebUI usage, Tests, Gotchas.
- [ ] Add `<Name>` to the module list in `AGENTS.md` ("Architecture (summary)" → **Modules**) and
  `.github\copilot-instructions.md` (`CLAUDE.md` only imports `AGENTS.md`), then run `pwsh eng/check-agent-docs.ps1`. Find any other lists with `git grep -n "Attendance, Bookings, Events"` and update them too. Also update
  `docs\architecture\*.md` wherever modules, schemas or event maps are listed.

## Step 4 — Replace the sample, then create the initial migration

1. Rename or replace the `Sample` aggregate, slice, endpoints, `SampleCreatedIntegrationEvent` and
   `SampleConfiguration` with your real model **before** you create the migration. If you don't, `Initial` creates a
   `samples` table.
2. Create the migration. The template includes a design-time factory (`<Name>DbContextFactory`), so the
   Infrastructure project is both the target and the startup project, and no database connection is needed:

   ```powershell
   $p = "src\Backend\Modules\<Name>\SilverbridgeWeb.Modules.<Name>.Infrastructure"
   dotnet ef migrations add Initial --project $p --startup-project $p --context <Name>DbContext --output-dir Database\Migrations
   ```

   This generates `Database\Migrations\<timestamp>_Initial.cs`, `<timestamp>_Initial.Designer.cs` and
   `<Name>DbContextModelSnapshot.cs`. The migration creates the `<name>` schema, the
   `outbox_messages`/`outbox_message_consumers`/`inbox_messages`/`inbox_message_consumers` tables and your entity tables.
3. Prepend `// <auto-generated />` to every generated file that doesn't already start with it. Usually only
   `<timestamp>_Initial.cs` needs it, because EF already adds the header to the Designer and snapshot files. Without
   it, the build fails with `error IDE0161: Convert to file-scoped namespace`.

   ```powershell
   Get-ChildItem "$p\Database\Migrations" -Filter *.cs |
       Where-Object { (Get-Content $_.FullName -TotalCount 1) -ne '// <auto-generated />' } |
       ForEach-Object { Set-Content $_.FullName -Value ("// <auto-generated />`r`n" + (Get-Content $_.FullName -Raw)) -NoNewline }
   ```

## Step 5 — Verify

```powershell
dotnet build                                                     # must report 0 Error(s); no new warnings
dotnet test --project test\SilverbridgeWeb.ArchitectureTests     # includes <Name>Module_ShouldNotHaveDependencyOn_AnyOtherModule
dotnet test --project src\Backend\Modules\<Name>\test\SilverbridgeWeb.Modules.<Name>.ArchitectureTests
```

Optionally run `dotnet run --project src\Aspire\SilverbridgeWeb.AppHost` (Docker required). The
`silverbridgeweb-migrator` log should show `Migration complete for <Name>DbContext.`, and the API should start.

## Common mistakes

- **Forgetting a composition root.** Each one fails differently:
  - Missing from `AddApplication`: `ISender` can't find handlers at runtime.
  - Missing from `AddModuleConfiguration`: `OutboxOptions`/`InboxOptions` bind to defaults (`IntervalInSeconds = 0`,
    `BatchSize = 0`), so the Quartz jobs are misconfigured.
  - Missing from the Migrator: tables are never created (`relation "<name>.outbox_messages" does not exist`).
  - Missing from the slnx: the projects are skipped by the build, the tests and CI.
- **`modules.<name>.json` key mismatch.** The top-level JSON key must be `<Name>` (PascalCase), because
  `<Name>Module.cs` reads `<Name>:Outbox` and `<Name>:Inbox`. The file name must use lower-case `<name>`, matching
  the `AddModuleConfiguration` entry.
- **Leaving the files in `config\`.** They must live in `src\Backend\API\SilverbridgeWeb.Api\`.
- **Running `dotnet sln add` without `--include-references false`.** It fails on the already-present Common projects.
- **Forgetting the `// <auto-generated />` header** on the migration: the build fails with IDE0161 and other analyzer errors.
- **Creating the migration before replacing the sample.** You then ship a `samples` table. Remove it with
  `dotnet ef migrations remove` (same arguments) and re-add it.
- **Referencing another module's Domain/Application/Infrastructure/Presentation.** Only `*.IntegrationEvents`
  projects may be referenced (add them to the consuming module's Presentation csproj). Register an
  `IIntegrationEventConsumer<T>` in `<Name>Module.cs` (see `NewsModule.AddConsumers`) and put the handler
  (`IntegrationEventHandler<T>`) in Presentation. See the `add-integration-event` skill.
- **Hard-coding the schema in SQL incorrectly.** Dapper SQL in handlers and the inbox/outbox jobs uses the literal
  schema `<name>.` (for example `<name>.outbox_messages`). Keep it identical to `Schemas.<Name>`.
- **Using `Guid.NewGuid()` or `var` where the type isn't apparent.** Use `Ulid.NewUlid().ToGuid()` and explicit
  types. Analyzers treat warnings as errors.
- **Adding `Version=` to a `PackageReference`.** Versions live only in `Directory.Packages.props`.
- **Module name that is a prefix of, or prefixed by, an existing module name.** NetArchTest's prefix matching
  makes the isolation tests unreliable.
- **Building `templates\` directly.** The template sources use placeholder relative paths and are not in the solution. Only build scaffolded output.
