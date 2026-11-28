# 0005: Per-module outbox/inbox with idempotent handlers

**Status:** Accepted (idempotent inbox added in PR #125; Matches retry/backoff added with the Team Tally integration, PR #255)

## Context

Modules communicate through integration events ([ADR 0001](0001-modular-monolith.md)). Publishing directly from a command handler would risk losing events (a crash after commit) or publishing events for changes that rolled back. Consumers in other modules must not break because of duplicates or partial failures.

## Decision

- **Transactional outbox per module.** `InsertOutboxMessagesInterceptor` writes domain events to `<schema>.outbox_messages` in the same `SaveChanges` transaction as the business change. A Quartz `ProcessOutboxJob` per module dispatches them to domain event handlers, which publish integration events through `IEventBus`.
- **Inbox per consuming module.** `IIntegrationEventConsumer<T>` stores incoming integration events in `<schema>.inbox_messages`. A Quartz `ProcessInboxJob` per module dispatches them to `IIntegrationEventHandler<T>`s.
- **Idempotency decorators.** `IdempotentDomainEventHandler<T>` and `IdempotentIntegrationEventHandler<T>` record `(message id, handler type name)` in `*_message_consumers` after a handler succeeds, and skip handlers already recorded.
- **Copies, not shared code.** Each module has its own copy of the jobs and decorators under `Infrastructure/Outbox` and `Infrastructure/Inbox`, with hard-coded schema names. *(Inferred reason: keeps modules independently changeable, as Matches shows.)*
- **Matches** extends its outbox with persisted retry state (`attempt_count`, `next_attempt_on_utc`, `exhausted_on_utc`), exponential backoff and 5 attempts, because a Team Tally completion must not be silently lost.

Details: [messaging.md](../architecture/messaging.md).

## Consequences

- Delivery is **at-least-once**. Consumers must be idempotent at business level as well as through the decorators, because the consumer marker is written on a separate connection after the handler.
- In the standard modules, a handler failure marks the message processed with an `error`. It is **not** retried automatically and needs manual follow-up. Only Matches retries.
- Fixes to the outbox/inbox pattern must be applied to every module's copy.
- New subscribers don't receive events published before they existed.
