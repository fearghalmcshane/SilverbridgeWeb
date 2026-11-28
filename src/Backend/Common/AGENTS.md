# Common projects — agent guide

These rules add to the root [AGENTS.md](../../../AGENTS.md).

> ⚠️ **Wide blast radius.** Every module and the API depend on these projects. Change them only when the change really is cross-cutting. Prefer a module-local solution, and never add module-specific code here.

| Project | Contains |
|---|---|
| `Common.Domain` | `Entity` (domain event collection, `Raise`), `DomainEvent`/`IDomainEvent`, `Result`/`Result<T>`, `Error`, `ErrorType`, `ValidationError` |
| `Common.Application` | CQRS abstractions (`ICommand`, `IQuery`, handlers, `ISender`, `MessageDispatcher` — **not MediatR**), pipeline behaviours (exception handling → logging → validation), `IEventBus`/`IntegrationEvent`/`IntegrationEventHandler<T>`, `DomainEventHandler<T>`, `ICacheService`, `IDateTimeProvider`, `IDbConnectionFactory`, `IPermissionService`, `SilverbridgeWebException` |
| `Common.Infrastructure` | Clerk JWT authentication, permission-based authorization (policy provider + claims transformation), Redis/in-memory caching, `EventBus`, base outbox/inbox message types and configurations, `InsertOutboxMessagesInterceptor`, Dapper connection factory, serializer settings |
| `Common.Presentation` | `IEndpoint`, `MapEndpoints()` discovery, `ApiResults.Problem` (Error → ProblemDetails), `Result.Match` extensions |

## Rules

- `Common.Domain` must not reference anything else. `Common.Application` references only `Common.Domain`.
- Changing a public abstraction (e.g. `ICommandHandler`, `IntegrationEvent`, `IEndpoint`) means updating **every** module. Build the whole solution and run every architecture test project.
- The exception pipeline wraps all downstream exceptions (including `OperationCanceledException`) in `SilverbridgeWebException`. Keep that contract.
- Mapping `ErrorType` to an HTTP status in `ApiResults` is part of the public API. Check WebUI API clients when changing it.

## Verify

```bash
dotnet build
dotnet test --filter-not-namespace "SilverbridgeWeb.WebUI.BrowserTests*" --ignore-exit-code 8
```
