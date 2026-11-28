# Events module

## Purpose / bounded context

Club events: categories, events and their ticket types. Administrators create events in `Draft`, add ticket types, then publish. Publishing is what makes an event visible to Ticketing and Attendance, through `EventPublishedIntegrationEvent`. Ticket type price changes are pushed to Ticketing.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Events.Domain`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain) |
| Application | [`SilverbridgeWeb.Modules.Events.Application`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.Events.Infrastructure`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Infrastructure) (composition root: [`EventsModule.cs`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Infrastructure/EventsModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Events.Presentation`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Events.IntegrationEvents`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`Category`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain/Categories/Category.cs) | `Id`, `Name`, `IsArchived` | `ChangeName` does nothing if the name is unchanged. The handler rejects archiving twice (`Categories.AlreadyArchived`). | `CategoryCreatedDomainEvent`, `CategoryNameChangedDomainEvent`, `CategoryArchivedDomainEvent` |
| [`Event`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain/Events/Event.cs) | `Id`, `CategoryId`, `Title`, `Description`, `Location`, `StartsAtUtc`, `EndsAtUtc?`, `Status` | The end cannot precede the start. `Publish()` works only from `Draft`. `Cancel()` fails if the event is already cancelled or has already started. `Reschedule` does nothing if the times are unchanged. | `EventCreatedDomainEvent`, `EventPublishedDomainEvent`, `EventRescheduledDomainEvent`, `EventCanceledDomainEvent` |
| [`TicketType`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain/TicketTypes/TicketType.cs) | `Id`, `EventId`, `Name`, `Price`, `Currency`, `Quantity` | `UpdatePrice` does nothing if the price is unchanged | `TicketTypePriceChangedDomainEvent` (`TicketTypeCreatedDomainEvent` exists but is never raised) |

[`EventStatus`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain/Events/EventStatus.cs): `Draft=0`, `Published=1`, `Completed=2`, `Canceled=3`. No code sets `Completed`.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `events` | `events:read` | `GetEventsQuery` | `Events` |
| GET | `events/{id}` | `events:read` | `GetEventQuery` (includes ticket types) | `Events` |
| GET | `events/search?categoryId&startDate&endDate&page=0&pageSize=15` | `events:search` | `SearchEventsQuery` (published only) | `Events` |
| POST | `events` | `events:update` | `CreateEventCommand` | `Events` |
| PUT | `events/{id}/publish` | `events:update` | `PublishEventCommand` → 204 | `Events` |
| PUT | `events/{id}/reschedule` | `events:update` | `RescheduleEventCommand` → 204 | `Events` |
| DELETE | `events/{id}/cancel` | `events:update` | `CancelEventCommand` → 204 | `Events` |
| GET | `ticket-types?eventId=` | `ticket-types:read` | `GetTicketTypesQuery` | `TicketTypes` |
| GET | `ticket-types/{id}` | `ticket-types:read` | `GetTicketTypeQuery` | `TicketTypes` |
| POST | `ticket-types` | `ticket-types:update` | `CreateTicketTypeCommand` | `TicketTypes` |
| PUT | `ticket-types/{id}/price` | `ticket-types:update` | `UpdateTicketTypePriceCommand` → 204 | `TicketTypes` |
| GET | `categories` | `categories:read` | `GetCategoriesQuery` | `Categories` |
| GET | `categories/{id}` | `categories:read` | `GetCategoryQuery` | `Categories` |
| POST | `categories` | `categories:update` | `CreateCategoryCommand` | `Categories` |
| PUT | `categories/{id}` | `categories:update` | `UpdateCategoryCommand` → 200 | `Categories` |
| PUT | `categories/{id}/archive` | `categories:update` | `ArchiveCategoryCommand` → 200 | `Categories` |

Sources: [`Presentation/Events`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Presentation/Events), [`Presentation/TicketTypes`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Presentation/TicketTypes), [`Presentation/Categories`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Presentation/Categories). These routes are not prefixed with the module name.

## Commands & queries

- **Commands:** `CreateEventCommand` (rejects a start date in the past), `PublishEventCommand` (requires at least one ticket type), `RescheduleEventCommand` (rejects a start in the past), `CancelEventCommand`, `CreateTicketTypeCommand` (price > 0, quantity > 0), `UpdateTicketTypePriceCommand`, `CreateCategoryCommand`, `UpdateCategoryCommand`, `ArchiveCategoryCommand`.
- **Queries** (Dapper SQL against `events.*`): `GetEventsQuery`, `GetEventQuery`, `SearchEventsQuery`, `GetTicketTypesQuery`, `GetTicketTypeQuery`, `GetCategoriesQuery`, `GetCategoryQuery`.

## Events published

| Integration event | Raised from | Published by | Consumers |
|---|---|---|---|
| [`EventPublishedIntegrationEvent`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.IntegrationEvents/EventPublishedIntegrationEvent.cs) (event and `TicketTypeModel` list) | `EventPublishedDomainEvent` | [`EventPublishedDomainEventHandler`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Application/Events/PublishEvent/EventPublishedDomainEventHandler.cs). It re-reads the event with `GetEventQuery`. | Ticketing, Attendance |
| [`TicketTypePriceChangedIntegrationEvent`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.IntegrationEvents/TicketTypePriceChangedIntegrationEvent.cs) | `TicketTypePriceChangedDomainEvent` | [`TicketTypePriceChangedDomainEventHandler`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Application/TicketTypes/UpdateTicketTypePrice/TicketTypePriceChangedDomainEventHandler.cs) | Ticketing |
| [`EventRescheduledIntegrationEvent`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.IntegrationEvents/EventRescheduledIntegrationEvent.cs) | None | **Never published.** `EventRescheduledDomainEventHandler` is a no-op. | None |

No integration event is published for cancellation, so cancelling an event in Events does **not** reach Ticketing.

## Events consumed

None. The inbox job is registered, but Presentation has no integration event handlers.

## Persistence

- Schema: `events` ([`Schemas.cs`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Infrastructure/Database/Schemas.cs)).
- DbContext: [`EventsDbContext`](../../src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Infrastructure/Database/EventsDbContext.cs).
- Tables: `events`, `categories`, `ticket_types`, plus the outbox and inbox tables. There is no `CategoryConfiguration`, so `categories` is mapped by convention.
- Migrations: only `20260107004606_CreateDatabase`.

## Configuration

| Key | `modules.events.json` | `.Development.json` |
|---|---|---|
| `Events:Outbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |
| `Events:Inbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |

The AppHost injects no module-specific environment variables.

## External integrations

None.

## WebUI usage

[`EventsApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/EventsApiClient.cs) calls `GET events`, `GET events/{id}` and `GET categories`.

## Tests

| Project | Run |
|---|---|
| [`SilverbridgeWeb.Modules.Events.ArchitectureTests`](../../src/Backend/Modules/Events/test/SilverbridgeWeb.Modules.Events.ArchitectureTests) | `dotnet test --project src/Backend/Modules/Events/test/SilverbridgeWeb.Modules.Events.ArchitectureTests` |

The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) also checks that Events is isolated from other modules. There are no unit or integration tests.

## Gotchas

- `Category.Create`, `Event.Create` and `TicketType.Create` use `Guid.NewGuid()`. This breaks the ULID rule in AGENTS.md.
- `SearchEventsQueryHandler` computes `OFFSET (Page - 1) * PageSize`, so pages are 1-based. The endpoint defaults `page` to `0`, which gives a negative offset. Callers should pass `page=1` or higher.
- `GetEvent/EventResponse` and `GetEvents/EventResponse` are two different records with the same name.
- Most domain events (`EventCreated`, `EventCanceled`, all category events) have no handler.
- Ticketing receives an event's ticket types once, at publish time. Ticket types added after publishing never reach Ticketing.
