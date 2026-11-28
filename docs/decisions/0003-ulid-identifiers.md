# 0003: ULID identifiers stored as `Guid`

**Status:** Accepted

## Context

Entities need identifiers that can be generated in application code (before the database insert) and that work as PostgreSQL `uuid` primary keys through EF Core. Random `Guid.NewGuid()` values are unordered. *(The ordering motivation is inferred: ULIDs are time-ordered, unlike random GUIDs, which gives better index locality and natural creation order.)*

## Decision

Generate new entity ids with the `Ulid` package and store them as `Guid`:

```csharp
Id = Ulid.NewUlid().ToGuid();
```

The Matches, News, Payments and Bookings entities, News blob names (`<lower-case ULID><ext>`), Ticketing ticket codes (`tc_<ULID>`) and payment request ids created by requesting modules use this pattern.

## Consequences

- Ids remain `Guid` in C# and `uuid` in PostgreSQL, so no converters are needed.
- **Legacy exception:** older modules still use `Guid.NewGuid()` for some entities (Events `Event`, `Category` and `TicketType`; Ticketing `Order`, `OrderItem`, `Payment` and `Ticket`; Users `User`), and `DomainEvent`'s parameterless constructor uses `Guid.NewGuid()` for event ids. New entities must use ULIDs. Don't change existing ids.
- Modules that request payments must generate the payment request id themselves (as a ULID) before publishing `PaymentRequestedIntegrationEvent`.
