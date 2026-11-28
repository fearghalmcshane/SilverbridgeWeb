# Attendance module

## Purpose / bounded context

Event check-in. Attendance keeps its own read-only copies of attendees (users), events and tickets, built from integration events published by Users, Events and Ticketing. Its only command is ticket check-in by the signed-in attendee. It publishes no integration events.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Attendance.Domain`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Domain) |
| Application | [`SilverbridgeWeb.Modules.Attendance.Application`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.Attendance.Infrastructure`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Infrastructure) (composition root: [`AttendanceModule.cs`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Infrastructure/AttendanceModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Attendance.Presentation`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Attendance.IntegrationEvents`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.IntegrationEvents). This project is empty and contains only the `.csproj`. |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`Attendee`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Domain/Attendees/Attendee.cs) | `Id` (= Users `UserId`), `Email`, `FirstName`, `LastName` | `CheckIn(ticket)` fails with `Tickets.InvalidCheckIn` if the ticket belongs to another attendee, and with `Tickets.DuplicateCheckIn` if the ticket is already used. Otherwise it marks the ticket used. | `AttendeeCheckedInDomainEvent`, `InvalidCheckInAttemptedDomainEvent`, `DuplicateCheckInAttemptedDomainEvent` |
| [`Event`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Domain/Events/Event.cs) | `Id` (= Events `EventId`), `Title`, `Description`, `Location`, `StartsAtUtc`, `EndsAtUtc?` | Copy of a published event | `EventCreatedDomainEvent` |
| [`Ticket`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Domain/Tickets/Ticket.cs) | `Id` (= Ticketing `TicketId`), `AttendeeId`, `EventId`, `Code`, `UsedAtUtc?` | `MarkAsUsed()` is internal and is only called through `Attendee.CheckIn` | `TicketCreatedDomainEvent`, `TicketUsedDomainEvent` |

The Application project contains **no domain event handlers**, so none of these domain events has any effect beyond the outbox.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| PUT | `attendees/check-in` | `tickets:check-in` | `CheckInAttendeeCommand(attendanceContext.AttendeeId, request.TicketId)` → 204 | `Attendees` |

Source: [`CheckInAttendee.cs`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation/Attendees/CheckInAttendee.cs). `Permissions.cs` also declares `event-statistics:read`, and `Tags.cs` declares `EventStatistics`, but no endpoint uses either.

## Commands & queries

| Type | Name | Notes |
|---|---|---|
| Command | `CheckInAttendeeCommand` | Saves even when check-in fails, so the failure domain events are stored, then logs a warning |
| Command | `CreateAttendeeCommand` | From `UserRegisteredIntegrationEvent` |
| Command | `UpdateAttendeeCommand` | From `UserProfileUpdatedIntegrationEvent` |
| Command | `CreateEventCommand` | From `EventPublishedIntegrationEvent`. The record lives in `Events/CreateEvent.cs`. |
| Command | `CreateTicketCommand` | From `TicketIssuedIntegrationEvent`. Fails if the attendee or the event is not there yet. |

There are no queries.

## Events published

None.

## Events consumed

The handlers live in Presentation and are registered as inbox consumers in `AttendanceModule.AddConsumers`.

| Integration event | Publisher | Handler | Dispatches |
|---|---|---|---|
| `UserRegisteredIntegrationEvent` | Users | `UserRegisteredIntegrationEventHandler` ([file](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation/Attendees/UserRegisteredIntegrationEventConsumer.cs)) | `CreateAttendeeCommand` |
| `UserProfileUpdatedIntegrationEvent` | Users | `UserProfileUpdatedIntegrationEventHandler` ([file](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation/Attendees/UserProfileUpdatedIntegrationEventConsumer.cs)) | `UpdateAttendeeCommand` |
| `EventPublishedIntegrationEvent` | Events | `EventPublishedIntegrationEventHandler` ([file](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation/Events/EventPublishedIntegrationEventConsumer.cs)) | `CreateEventCommand` |
| `TicketIssuedIntegrationEvent` | Ticketing | `TicketIssuedIntegrationEventHandler` ([file](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Presentation/Tickets/TicketIssuedIntegrationEventConsumer.cs)) | `CreateTicketCommand` (uses `CustomerId` as `AttendeeId`) |

A failed `Result` throws `SilverbridgeWebException`, so the inbox retries the message.

## Persistence

- Schema: `attendance` ([`Schemas.cs`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Infrastructure/Database/Schemas.cs)). The migrations history table is also in this schema.
- DbContext: [`AttendanceDbContext`](../../src/Backend/Modules/Attendance/SilverbridgeWeb.Modules.Attendance.Infrastructure/Database/AttendanceDbContext.cs). It implements `IUnitOfWork` and uses a snake_case naming convention.
- Tables: `attendees`, `events`, `tickets`, plus `outbox_messages`, `outbox_message_consumers`, `inbox_messages` and `inbox_message_consumers`. `tickets.code` (max length 30) has a unique index.
- Migrations: only `20260107004531_CreateDatabase`.

## Configuration

| Key | `modules.attendance.json` | `.Development.json` |
|---|---|---|
| `Attendance:Outbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |
| `Attendance:Inbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |

The AppHost injects no module-specific environment variables.

## External integrations

None.

## WebUI usage

No WebUI API client calls this module.

## Tests

| Project | Run |
|---|---|
| [`SilverbridgeWeb.Modules.Attendance.ArchitectureTests`](../../src/Backend/Modules/Attendance/test/SilverbridgeWeb.Modules.Attendance.ArchitectureTests) | `dotnet test --project src/Backend/Modules/Attendance/test/SilverbridgeWeb.Modules.Attendance.ArchitectureTests` |

The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) also checks that Attendance is isolated from other modules. There are no unit or integration tests.

## Gotchas

- `AttendeeId` comes from `ClaimsPrincipal.GetUserId()` (the `sub` claim) through `IAttendanceContext`. The claims transformation adds a `sub` claim holding the Users-module user id, which is also the attendee id.
- Creating a ticket depends on ordering: `TicketIssuedIntegrationEvent` fails until the attendee (from Users) and the event (from Events) have been copied. The inbox retry covers this.
- The create handlers insert without checking for an existing row. They rely on the inbox's `IdempotentIntegrationEventHandler` decorator for at-least-once delivery.
- The handler class is `CheckInAttendeeCommandCommandHandler`, with "Command" twice. Consumer files are named `*Consumer.cs` but contain `*Handler` classes.
