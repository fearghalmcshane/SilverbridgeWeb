# Modules

How a backend module is built, and the conventions every module follows. Module-specific details (endpoints, events, configuration) are in [docs/modules/](../modules/).

## Module anatomy

Modules live in `src/Backend/Modules/<Module>/`:

```
SilverbridgeWeb.Modules.<Module>.Domain/             # Entities (derive from Entity), domain events, <Entity>Errors, repository interfaces
SilverbridgeWeb.Modules.<Module>.Application/        # <Feature>/ folders: Command|Query + Handler + Validator; domain event handlers; abstractions (IUnitOfWork, ...)
SilverbridgeWeb.Modules.<Module>.Infrastructure/     # <Module>Module.cs (Add<Module>Module), Database/, Outbox/, Inbox/, repositories, external clients
SilverbridgeWeb.Modules.<Module>.Presentation/       # IEndpoint classes per feature, Permissions, Tags, integration event handlers
SilverbridgeWeb.Modules.<Module>.IntegrationEvents/  # Public contract: the only project other modules may reference
test/                                                # <Module>.ArchitectureTests / .UnitTests / .IntegrationTests
```

Variations in the current code:

| Module | Differences |
|---|---|
| Foireann | Only Application, Infrastructure and Presentation. No Domain, database, outbox or inbox. It wraps an external API (see [foireann.md](../integrations/foireann.md)). |
| Bookings | Its DbContext maps the outbox/inbox tables, but it has no `Outbox/` or `Inbox/` processing jobs, publishes and consumes no integration events, and has no test projects. |
| Coaching, Social | No outbox or inbox: they publish and consume no integration events (see [coaching.md](../modules/coaching.md) and [social.md](../modules/social.md)). |
| Matches | Has an outbox (with retry/backoff) but no inbox. |
| Attendance, Bookings | Their `IntegrationEvents` projects contain no events yet. |

Some modules read data with Dapper over `IDbConnectionFactory` in query handlers (Coaching, Events, News, Payments, Ticketing, Users) and write with EF Core. Follow the pattern already used in the module you are editing.

## Layer rules

| Layer | May depend on |
|---|---|
| Domain | `Common.Domain` only |
| Application | Domain, `Common.Application` |
| Infrastructure | Application, Domain, `Common.Infrastructure` |
| Presentation | Application, Domain, `Common.Presentation` |
| IntegrationEvents | `Common.Application` (for the `IntegrationEvent` base class) |

A module never references another module, except that module's `*.IntegrationEvents` project. NetArchTest enforces this globally in [test/SilverbridgeWeb.ArchitectureTests/Layers/ModuleTests.cs](../../test/SilverbridgeWeb.ArchitectureTests/Layers/ModuleTests.cs), and per module in `test/<Module>.ArchitectureTests`.

## CQRS: custom dispatcher (not MediatR)

Source: [src/Backend/Common/SilverbridgeWeb.Common.Application/Messaging](../../src/Backend/Common/SilverbridgeWeb.Common.Application/Messaging)

- `ICommand` → `IRequest<Result>`, `ICommand<TResponse>` → `IRequest<Result<TResponse>>`, `IQuery<TResponse>` → `IRequest<Result<TResponse>>`.
- Handlers implement `ICommandHandler<TCommand>` / `ICommandHandler<TCommand, TResponse>` / `IQueryHandler<TQuery, TResponse>`. They are `internal sealed` and live next to their command or query.
- `ISender.Send(request, ct)` is implemented by `MessageDispatcher`. It resolves `IRequestHandler<TRequest, TResponse>` from DI, wraps it in every registered `IPipelineBehavior<,>`, and invokes it by reflection.
- `AddApplication(Assembly[])` in [ApplicationConfiguration.cs](../../src/Backend/Common/SilverbridgeWeb.Common.Application/ApplicationConfiguration.cs) registers `ISender`, the behaviours, every `IRequestHandler<,>` in the given assemblies (scoped), and FluentValidation validators (`includeInternalTypes: true`).

```csharp
public sealed record CreateEventCommand(
    Guid CategoryId, string Title, string Description, string Location,
    DateTime StartsAtUtc, DateTime? EndsAtUtc) : ICommand<Guid>;

internal sealed class CreateEventCommandHandler(
    IDateTimeProvider dateTimeProvider,
    ICategoryRepository categoryRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateEventCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        if (request.StartsAtUtc < dateTimeProvider.UtcNow)
        {
            return Result.Failure<Guid>(EventErrors.StartDateInPast);
        }
        // ... load category, Event.Create(...), insert ...
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result.Value.Id;
    }
}
```

([Events/CreateEvent](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Application/Events/CreateEvent))

### Pipeline behaviours

Source: [src/Backend/Common/SilverbridgeWeb.Common.Application/Behaviours](../../src/Backend/Common/SilverbridgeWeb.Common.Application/Behaviours). They are registered in this order, and the first registered is the outermost:

1. **`ExceptionHandlingPipelineBehavior`** catches *any* exception from the inner pipeline, including `OperationCanceledException`. It logs the exception and rethrows it wrapped in `SilverbridgeWebException(requestName, innerException)`. The API's `GlobalExceptionHandler` then returns a 500 problem.
2. **`RequestLoggingPipelineBehavior`** (only for `TResponse : Result`) logs `"{Module} Module: Processing request {RequestName}"`. On completion it logs success, or the error code at Error level. The module name is the third segment of the request's namespace.
3. **`ValidationPipelineBehavior`** runs every `IValidator<TRequest>`. On failure it returns a `Result`/`Result<T>` failure carrying a `ValidationError` (one `Error.Problem(code, message)` per failure) without calling the handler. For non-`Result` responses it throws `ValidationException`.

## Result and Error

Source: [src/Backend/Common/SilverbridgeWeb.Common.Domain](../../src/Backend/Common/SilverbridgeWeb.Common.Domain)

- `Result` has `IsSuccess`, `IsFailure` and `Error`. `Result<T>` adds `Value`, which throws if accessed on failure. A value converts implicitly to `Result<T>` (null becomes `Error.NullValue`).
- `Error(code, description, ErrorType)` has factories `Failure`, `NotFound`, `Problem` and `Conflict`. `ValidationError` holds an `Errors` array.
- Expected failures are static `Error`s in `<Entity>Errors` classes in the Domain, not exceptions.

`ApiResults.Problem(result)` ([ApiResults.cs](../../src/Backend/Common/SilverbridgeWeb.Common.Presentation/Results/ApiResults.cs)) maps `ErrorType` to a ProblemDetails response:

| ErrorType | Status | Title / detail |
|---|---|---|
| `Validation`, `Problem` | 400 | error code / description (+ `errors` extension for `ValidationError`) |
| `NotFound` | 404 | error code / description |
| `Conflict` | 409 | error code / description |
| `Failure` (default) | 500 | "Server failure" / "An unexpected error occurred" |

`ResultExtensions.Match(onSuccess, onFailure)` lets endpoints finish with `result.Match(Results.Ok, ApiResults.Problem)`.

## Endpoints

Source: [src/Backend/Common/SilverbridgeWeb.Common.Presentation/Endpoints](../../src/Backend/Common/SilverbridgeWeb.Common.Presentation/Endpoints)

There is one `internal sealed` class per endpoint, implementing `IEndpoint`, in `Presentation/<Feature>/`. `AddEndpoints(Presentation.AssemblyReference.Assembly)` (called from each `Add<Module>Module`) registers them, and `app.MapEndpoints()` in the API maps them.

```csharp
internal sealed class CreateEvent : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("events", async (Request request, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new CreateEventCommand(
                request.CategoryId, request.Title, request.Description,
                request.Location, request.StartsAtUtc, request.EndsAtUtc));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ModifyEvents)
        .WithTags(Tags.Events);
    }

    internal sealed class Request { /* init-only properties */ }
}
```

([Events.Presentation/Events/CreateEvent.cs](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Presentation/Events/CreateEvent.cs))

Routes have no global prefix and start with the module's area (`events`, `users/...`, `payments/...`). Each Presentation project has `Tags.cs` (OpenAPI grouping) and usually `Permissions.cs`.

## Authentication and authorization

Source: [src/Backend/Common/SilverbridgeWeb.Common.Infrastructure](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure) (`Authentication/`, `Authorization/`)

- **Authentication:** JWT bearer with `Authority = Clerk:Authority`. Audience validation is off because Clerk tokens have no audience claim by default. See [clerk.md](../integrations/clerk.md).
- **Claims enrichment:** `CustomClaimsTransformation` calls `IPermissionService` (implemented by the Users module through `GetUserPermissionsQuery`). It adds `sub` (internal user id), display name and one `permission` claim per permission. If the lookup fails, it throws `SilverbridgeWebException`.
- **Permission policies:** `PermissionAuthorizationPolicyProvider` creates a policy on demand for any policy name, so `.RequireAuthorization("events:update")` requires a `permission` claim with that exact value (`PermissionAuthorizationHandler`).
- **Permission codes** are `internal const string` values in each module's `Presentation/Permissions.cs` (for example `events:read`, `events:update`, `users:roles:update`). Roles (`Administrator`, `Booking Administrator`, `Communications Officer`, `Treasurer`, `Member`) and the role→permission mapping are seeded in the Users module's EF configuration (`HasData`) and migrations. New permissions need a Users migration.
- The WebUI mirrors codes in [Services/Authorization](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Authorization) (`AppPermissions`, `AppRoles`). UI gating is cosmetic; the API enforces authorization.
- Endpoints with no `RequireAuthorization` are anonymous, because no fallback policy is configured. Webhook endpoints use `.AllowAnonymous()` and verify signatures instead.

## Module registration

Each Infrastructure project exposes `Add<Module>Module(this IServiceCollection, IConfiguration)`. For example, [EventsModule.cs](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Infrastructure/EventsModule.cs):

- registers domain event handlers from the Application assembly, each decorated (Scrutor `Decorate`) with `IdempotentDomainEventHandler<T>`
- registers integration event handlers from the Presentation assembly, each decorated with `IdempotentIntegrationEventHandler<T>`
- registers `IIntegrationEventConsumer<T>` for each integration event the module consumes (`AddConsumers`)
- registers the `DbContext` (Npgsql, migrations history table in the module schema, `InsertOutboxMessagesInterceptor`, snake_case naming), `IUnitOfWork` and repositories
- binds `<Module>:Outbox` / `<Module>:Inbox` options and the Quartz jobs
- calls `AddEndpoints(Presentation.AssemblyReference.Assembly)`

## Adding a module: composition roots

Scaffold the projects with the `sbw-module` template in [templates/SilverbridgeWeb.Module](../../templates/SilverbridgeWeb.Module) (see the `add-module` skill). Then wire every composition root:

1. **API** [src/Backend/API/SilverbridgeWeb.Api/Program.cs](../../src/Backend/API/SilverbridgeWeb.Api/Program.cs):
   - add `SilverbridgeWeb.Modules.<X>.Application.AssemblyReference.Assembly` to the `AddApplication([...])` list
   - add `"<x>"` to `builder.Configuration.AddModuleConfiguration([...])`
   - call `builder.Services.Add<X>Module(builder.Configuration);`
   - add a project reference to the module's Infrastructure project
2. **Module config:** `src/Backend/API/SilverbridgeWeb.Api/modules.<x>.json` (required; `AddModuleConfiguration` loads it with `optional: false`) and `modules.<x>.Development.json` (optional). Use sections such as `"<X>": { "Outbox": {...}, "Inbox": {...} }`. Never put secrets here.
3. **Migrator** (if the module has a DbContext), in [src/Backend/SilverbridgeWeb.Migrator](../../src/Backend/SilverbridgeWeb.Migrator):
   - `Program.cs`: `builder.Services.AddDbContext<<X>DbContext>(...)` with `MigrationsHistoryTable(HistoryRepository.DefaultTableName, "<schema>")` and `UseSnakeCaseNamingConvention()`
   - `MigratorWorker.cs`: `await MigrateAsync<<X>DbContext>(stoppingToken);`
   - a project reference to the module's Infrastructure project
4. **Solution:** add every new project to [SilverbridgeWeb.slnx](../../SilverbridgeWeb.slnx).
5. **Global architecture tests** [test/SilverbridgeWeb.ArchitectureTests](../../test/SilverbridgeWeb.ArchitectureTests): add `<X>Namespace` / `<X>IntegrationEventsNamespace` to `Abstractions/BaseTest.cs`, add a `<X>Module_ShouldNotHaveDependencyOn_AnyOtherModule` test, add the new namespace to every other module's lists in `Layers/ModuleTests.cs`, and reference the projects.
6. **Per-module architecture tests:** `src/Backend/Modules/<X>/test/SilverbridgeWeb.Modules.<X>.ArchitectureTests`.
7. **WebUI** (optional, if the UI needs it): a typed client in `src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/`, registered in the WebUI `Program.cs` with base address `https+http://silverbridgeweb-api/` and `.AddHttpMessageHandler<AuthorizationHandler>()` when authenticated.
8. **Secrets** (optional): add an AppHost parameter and pass it to the API with `.WithEnvironment("<X>__Key", param)`. See [overview.md](overview.md).
9. **Docs:** add `docs/modules/<x>.md`, and add the module to [messaging.md](messaging.md#cross-module-event-map) if it publishes or consumes events.

## Related

- [messaging.md](messaging.md): domain and integration events
- [persistence.md](persistence.md): DbContexts and migrations
- [ADR 0002](../decisions/0002-custom-dispatcher-not-mediatr.md): why a custom dispatcher
