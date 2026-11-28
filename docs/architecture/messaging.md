# Messaging: domain events, outbox, inbox

Modules never call each other. They exchange **integration events** through an in-process event bus, with a transactional **outbox** on the publishing side and an **inbox** on the consuming side. Each module runs its own copy of this machinery against its own schema.

## End-to-end flow

```mermaid
sequenceDiagram
    participant H as Command handler (module A)
    participant DB as A.outbox_messages
    participant OJ as A ProcessOutboxJob (Quartz)
    participant DH as Domain event handler (A.Application)
    participant Bus as IEventBus (EventBus)
    participant IN as B.inbox_messages
    participant IJ as B ProcessInboxJob (Quartz)
    participant IH as IIntegrationEventHandler (B.Presentation)

    H->>DB: SaveChanges: entity + OutboxMessage in one transaction
    OJ->>DB: SELECT unprocessed ... FOR UPDATE
    OJ->>DH: Handle(domainEvent) via IdempotentDomainEventHandler
    DH->>Bus: PublishAsync(integrationEvent)
    Bus->>IN: IIntegrationEventConsumer<T>: INSERT inbox message
    OJ->>DB: mark processed_on_utc (+ error)
    IJ->>IN: SELECT unprocessed ... FOR UPDATE
    IJ->>IH: Handle(integrationEvent) via IdempotentIntegrationEventHandler
    IJ->>IN: mark processed_on_utc (+ error)
```

1. **Raise:** an aggregate derived from `Entity` ([Entity.cs](../../src/Backend/Common/SilverbridgeWeb.Common.Domain/Entity.cs)) calls `Raise(new XDomainEvent(...))`. Domain events derive from `DomainEvent` (`Id`, `OccurredOnUtc`).
2. **Outbox write:** `InsertOutboxMessagesInterceptor` ([source](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Outbox/InsertOutboxMessagesInterceptor.cs)) runs on `SavingChangesAsync`. It drains `DomainEvents` from every tracked `Entity` and adds one `OutboxMessage` per event (`Id` = domain event id, `Type`, `Content` = Newtonsoft JSON with type names, `OccurredOnUtc`). The message commits atomically with the business change into `<schema>.outbox_messages`.
3. **Outbox processing:** each module's `Infrastructure/Outbox/ProcessOutboxJob` is a `[DisallowConcurrentExecution]` Quartz job, scheduled every `<Module>:Outbox:IntervalInSeconds`. In one transaction it selects up to `BatchSize` unprocessed messages ordered by `occurred_on_utc` (`FOR UPDATE`), deserializes each one, and invokes every `IDomainEventHandler` for that type from the module's Application assembly.
4. **Publish:** a domain event handler (`DomainEventHandler<T>` in Application, usually named `<Event>DomainEventHandler`) maps the domain event to an integration event and calls `IEventBus.PublishAsync`.
5. **Event bus:** `EventBus` ([source](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Eventbus/EventBus.cs)) is in-process. It resolves every `IIntegrationEventConsumer<T>` registered by any module (in each module's `AddConsumers`) and calls them one after another.
6. **Inbox write:** each consuming module's `Inbox/IntegrationEventConsumer<T>` inserts the event into `<schema>.inbox_messages` (`id` = integration event id).
7. **Inbox processing:** `Infrastructure/Inbox/ProcessInboxJob` works like the outbox job, but resolves `IIntegrationEventHandler`s from the module's **Presentation** assembly.
8. **Handle:** the integration event handler (`IntegrationEventHandler<T>` in Presentation) usually sends a command through `ISender`.

Integration events derive from `IntegrationEvent` (`Id`, `OccurredOnUtc`) in `Common.Application` and live in the publishing module's `*.IntegrationEvents` project. Consumers reference that project only.

## Idempotency decorators

Every module with an outbox/inbox registers decorators with Scrutor in `<Module>Module.cs`:

- `Outbox/IdempotentDomainEventHandler<T>` wraps every domain event handler.
- `Inbox/IdempotentIntegrationEventHandler<T>` wraps every integration event handler.

Each decorator keys on **(event id, decorated handler type name)** (`decorated.GetType().Name`):

1. On a new connection from `IDbConnectionFactory`, it checks `<schema>.outbox_message_consumers` / `inbox_message_consumers` for `(message id, name)`. If a row exists, it returns without calling the handler.
2. Otherwise it calls the handler.
3. After the handler succeeds, it inserts the consumer marker **on that separate connection**, outside the job's transaction.

So one handler that has already succeeded for an event is skipped when the message is reprocessed, while other handlers for the same event still run. Because the marker is written after the handler and outside the handler's own transaction, a crash between the two can still run the handler twice. Handlers must be idempotent at business level too, for example the Matches "first completion per Team Tally match wins" rule, or the unique source index on News match reports.

## Delivery semantics

- **At-least-once.** Any consumer may see an event more than once. Do not rely on ordering across modules.
- **Standard modules don't retry.** In Attendance, Events, News, Payments, Ticketing and Users, if a handler throws, the job logs the exception and still sets `processed_on_utc` with the exception text in `error`. The message is **not** retried automatically. Find failures with `SELECT * FROM <schema>.outbox_messages WHERE error IS NOT NULL` (likewise for `inbox_messages`).
- **Duplicate inbox inserts.** Only the Payments consumer uses `ON CONFLICT (id) DO NOTHING`. The other consumers do a plain `INSERT`, so publishing the same integration event id twice into those modules fails the publishing handler with a primary-key violation.
- **`OperationCanceledException`** from job shutdown is rethrown, which rolls back the batch, so the messages are picked up again on the next run.
- **No history replay.** A newly added consumer does not receive events published before it was registered.

### Matches: extended retry and backoff

The Matches outbox ([ProcessOutboxJob.cs](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Outbox/ProcessOutboxJob.cs)) differs:

- It selects with `FOR UPDATE SKIP LOCKED`, skipping messages with `exhausted_on_utc` set or a future `next_attempt_on_utc`.
- On failure it increments `attempt_count` and schedules `next_attempt_on_utc = now + 10s × 2^(attempt−1)` (10s, 20s, 40s, 80s). The 5th failure (`MaxAttempts = 5`, a constant in code) sets `exhausted_on_utc` and leaves the message unprocessed with its latest `error`.
- Success sets `processed_on_utc` and clears `error` / `next_attempt_on_utc`.
- `modules.matches.json` configures only `Matches:Outbox:IntervalInSeconds` and `BatchSize` (`MatchesOutboxOptions`, defaults 10 / 20).
- Matches has no inbox.

The SQL to inspect and replay exhausted messages is in [team-tally.md](../integrations/team-tally.md#outbox-retries-and-replay).

### Configuration

`modules.<module>.json` in the API project sets `<Module>:Outbox` and `<Module>:Inbox` (`IntervalInSeconds`, `BatchSize`). Production values are 5s / 50 for most modules, 2s / 50 for Payments, and 10s / 20 for the Matches outbox. Foireann has no database. Bookings maps the outbox/inbox tables but runs no outbox or inbox jobs.

## Cross-module event map

Publishers are the domain event handlers that call `IEventBus.PublishAsync`. Consumers are `IntegrationEventHandler<T>` classes in the consuming module's Presentation project, with a matching `IIntegrationEventConsumer<T>` registration in its `<Module>Module.AddConsumers`.

| Integration event | Published by (module / handler) | Consumed by (module / handler) |
|---|---|---|
| `UserRegisteredIntegrationEvent` | Users / `UserRegisteredDomainEventHandler` | Attendance / `Attendees.UserRegisteredIntegrationEventConsumer`; Ticketing / `Customers.UserRegisteredIntegrationEventConsumer`; Payments / `Payers.UserRegisteredIntegrationEventHandler` |
| `UserProfileUpdatedIntegrationEvent` | Users / `UserProfileUpdatedDomainEventHandler` | Attendance / `Attendees.UserProfileUpdatedIntegrationEventConsumer`; Ticketing / `Customers.UserProfileUpdatedIntegrationEventConsumer`; Payments / `Payers.UserProfileUpdatedIntegrationEventHandler` |
| `EventPublishedIntegrationEvent` | Events / `EventPublishedDomainEventHandler` | Attendance / `Events.EventPublishedIntegrationEventConsumer`; Ticketing / `Events.EventPublishedIntegrationEventConsumer` |
| `TicketTypePriceChangedIntegrationEvent` | Events / `TicketTypePriceChangedDomainEventHandler` | Ticketing / `TicketTypes.TicketTypePriceChangedIntegrationEventConsumer` |
| `EventRescheduledIntegrationEvent` | *(defined in Events but not published)* | none |
| `TicketIssuedIntegrationEvent` | Ticketing / `TicketCreatedDomainEventHandler` | Attendance / `Tickets.TicketIssuedIntegrationEventConsumer` |
| `OrderCreatedIntegrationEvent` | Ticketing / `OrderCreatedDomainEventHandler` | none |
| `TicketArchivedIntegrationEvent` | Ticketing / `TicketArchivedDomainEventHandler` | none |
| `TicketTypeSoldOutIntegrationEvent` | Ticketing / `TicketTypeSoldOutDomainEventHandler` | none |
| `ArticlePublishedIntegrationEvent` | News / `ArticlePublishedDomainEventHandler` | none |
| `MatchCompletedIntegrationEvent` | Matches / `MatchCompletedDomainEventHandler` | News / `Matches.MatchCompletedIntegrationEventHandler` (creates a draft match report) |
| `PaymentRequestedIntegrationEvent` | Any requesting module (contract). Currently only the Development-only endpoint `POST payments/dev/requests` (Payments / `CreateTestPaymentRequest`) publishes it directly. | Payments / `PaymentRequests.PaymentRequestedIntegrationEventHandler` |
| `PaymentRequestCancelledIntegrationEvent` | Any requesting module (contract). No publisher yet. | Payments / `PaymentRequests.PaymentRequestCancelledIntegrationEventHandler` |
| `RefundRequestedIntegrationEvent` | Any requesting module (contract). No publisher yet. | Payments / `Refunds.RefundRequestedIntegrationEventHandler` |
| `SubscriptionCancellationRequestedIntegrationEvent` | Any requesting module (contract). No publisher yet. | Payments / `Subscriptions.SubscriptionCancellationRequestedIntegrationEventHandler` |
| `PaymentSucceededIntegrationEvent` | Payments / `PaymentRequestSucceededDomainEventHandler` | none yet |
| `PaymentFailedIntegrationEvent` | Payments / `PaymentRequestFailedDomainEventHandler` | none yet |
| `PaymentExpiredIntegrationEvent` | Payments / `PaymentRequestExpiredDomainEventHandler` | none yet |
| `PaymentRefundedIntegrationEvent` | Payments / `PaymentRefundedDomainEventHandler` | none yet |
| `PaymentRefundFailedIntegrationEvent` | Payments / `PaymentRefundFailedDomainEventHandler` | none yet |
| `SubscriptionActivatedIntegrationEvent` | Payments / `SubscriptionActivatedDomainEventHandler` | none yet |
| `SubscriptionPaymentSucceededIntegrationEvent` | Payments / `SubscriptionPaymentSucceededDomainEventHandler` | none yet |
| `SubscriptionPaymentFailedIntegrationEvent` | Payments / `SubscriptionPaymentFailedDomainEventHandler` | none yet |
| `SubscriptionCancelledIntegrationEvent` | Payments / `SubscriptionCancelledDomainEventHandler` | none yet |

Payments outcome events carry `Source` and `SourceReference`. Consumers must ignore events whose `Source` is not theirs. See [stripe.md](../integrations/stripe.md).

Keep this table up to date when you add, publish or consume an integration event (see the `add-integration-event` skill).

## Related

- [ADR 0005](../decisions/0005-per-module-outbox-inbox-idempotency.md): per-module outbox/inbox and idempotency
- [persistence.md](persistence.md): where `outbox_messages` / `inbox_messages` live
