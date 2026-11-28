# 0004: One PostgreSQL schema per module

**Status:** Accepted

## Context

Modules must own their data ([ADR 0001](0001-modular-monolith.md)), but running a separate database server per module would add cost and operational overhead for a club website. *(Inferred.)*

## Decision

Use one PostgreSQL database (`silverbridgeDb`) with **one schema per module**:

- Each module has `Infrastructure/Database/Schemas.cs` and its own `<Module>DbContext` with `HasDefaultSchema(Schemas.<Module>)`.
- Each DbContext keeps its EF migrations history table in its own schema (`MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.<Module>)`), so modules migrate independently.
- Each schema has its own `outbox_messages`, `outbox_message_consumers`, `inbox_messages` and `inbox_message_consumers` tables.
- Tables and columns use snake_case (`UseSnakeCaseNamingConvention`).

See [persistence.md](../architecture/persistence.md).

## Consequences

- There is a single database to provision, back up and connect to.
- **No cross-schema queries, joins or foreign keys.** Data another module needs is copied into its own schema through integration events (for example Users → Attendance/Ticketing/Payments copies of user data).
- Raw SQL must be schema-qualified (`events.outbox_messages`).
- A module could be moved to its own database later by changing its connection string. *(Inferred.)*
