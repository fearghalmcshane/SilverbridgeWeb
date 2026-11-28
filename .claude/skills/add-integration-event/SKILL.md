---
name: add-integration-event
description: Publishes an integration event from one backend module and/or consumes it in another, using the outbox → IEventBus → inbox pipeline (domain event, domain event handler, <Module>.IntegrationEvents contract, IntegrationEventHandler in the consumer's Presentation layer, consumer registration, idempotent decorator). Use when asked to "notify another module", "react to X in module Y", "publish an integration event", "consume UserRegistered/MatchCompleted/...", "cross-module communication", "add an inbox handler", or when a module needs data owned by another module. Not for calls inside one module (use add-feature-slice).
---

# Add an integration event (publish and/or consume)

Modules never reference each other; they exchange integration events. Pipeline:

```
aggregate.Raise(XDomainEvent)                       (publisher Domain)
  → SaveChanges: InsertOutboxMessagesInterceptor writes <schema>.outbox_messages
  → ProcessOutboxJob (Quartz) → XDomainEventHandler  (publisher Application, wrapped by IdempotentDomainEventHandler)
  → IEventBus.PublishAsync(XIntegrationEvent)        (contract in publisher's *.IntegrationEvents)
  → IntegrationEventConsumer<T> writes <consumer schema>.inbox_messages   (one per registered consumer module)
  → ProcessInboxJob → XIntegrationEventHandler        (consumer Presentation, wrapped by IdempotentIntegrationEventHandler)
```

Delivery is **at-least-once** at every hop, so every handler must be safe to run twice.

Reference implementation (Matches → News):

| Piece | File |
|---|---|
| Domain event | `src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Domain/Matches/MatchCompletedDomainEvent.cs` |
| Domain event handler (publishes) | `src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Application/Matches/CaptureMatchCompletion/MatchCompletedDomainEventHandler.cs` |
| Contract | `src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.IntegrationEvents/MatchCompletedIntegrationEvent.cs` |
| Consumer handler | `src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Matches/MatchCompletedIntegrationEventHandler.cs` |
| Consumer registration | `AddConsumers()` in `src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/NewsModule.cs` |
| Idempotent command behind it | `src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application/Articles/CreateMatchReportFromCompletion/` |
| Inbox integration test | `src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.IntegrationTests/MatchCompletedInboxPostgreSqlTests.cs` |

## Publish (in module A)

1. **Domain event** in `A.Domain/<Aggregate>/`, named `{Entity}{Action}DomainEvent`:

   ```csharp
   public sealed class ArticlePublishedDomainEvent(Guid articleId, string title) : DomainEvent
   {
       public Guid ArticleId { get; init; } = articleId;

       public string Title { get; init; } = title;
   }
   ```

   Raise it from the aggregate method: `Raise(new ArticlePublishedDomainEvent(Id, Title));`. It is persisted to the outbox when the
   command handler calls `IUnitOfWork.SaveChangesAsync`.

2. **Integration event contract** in `A.IntegrationEvents` (references only `Common.Application`), named
   `{Entity}{Action}IntegrationEvent`. Pass `id` and `occurredOnUtc` to the base class; use `{ get; init; }` properties
   (Newtonsoft deserialises them):

   ```csharp
   using SilverbridgeWeb.Common.Application.EventBus;

   namespace SilverbridgeWeb.Modules.News.IntegrationEvents;

   public sealed class ArticlePublishedIntegrationEvent : IntegrationEvent
   {
       public ArticlePublishedIntegrationEvent(Guid id, DateTime occurredOnUtc, Guid articleId, string title)
           : base(id, occurredOnUtc)
       {
           ArticleId = articleId;
           Title = title;
       }

       public Guid ArticleId { get; init; }

       public string Title { get; init; }
   }
   ```

   Put only what consumers need; use primitives/records defined in the same project (e.g. `Events.IntegrationEvents/TicketTypeModel.cs`).

3. **Domain event handler** in `A.Application/<Aggregate>/<Feature>/`, `internal sealed`, name ends with `DomainEventHandler`.
   Reuse the domain event's `Id` and `OccurredOnUtc` so a retried outbox message produces the *same* integration event id
   (that is what the consumer inbox de-duplicates on):

   ```csharp
   internal sealed class ArticlePublishedDomainEventHandler(IEventBus eventBus)
       : DomainEventHandler<ArticlePublishedDomainEvent>
   {
       public override async Task Handle(ArticlePublishedDomainEvent domainEvent, CancellationToken cancellationToken = default)
       {
           await eventBus.PublishAsync(
               new ArticlePublishedIntegrationEvent(
                   domainEvent.Id,
                   domainEvent.OccurredOnUtc,
                   domainEvent.ArticleId,
                   domainEvent.Title),
               cancellationToken);
       }
   }
   ```

   Either carry the data on the domain event (News `ArticlePublishedDomainEventHandler`, Matches) or load it with a query
   via `ISender` and throw `SilverbridgeWebException` if it fails (Events `EventPublishedDomainEventHandler`).

   Domain event handlers are discovered by `AddDomainEventHandlers()` in `A.Infrastructure/<A>Module.cs` (scan of the
   Application assembly + `IdempotentDomainEventHandler` decorator) — no registration needed. Throw on failure so the
   outbox job records the error and retries.

## Consume (in module B)

4. **Project reference**: add the publisher's contract project to **B.Presentation** only:
   `<ProjectReference Include="..\..\<A>\SilverbridgeWeb.Modules.<A>.IntegrationEvents\SilverbridgeWeb.Modules.<A>.IntegrationEvents.csproj" />`
   (see `News.Presentation.csproj`). B.Infrastructure gets it transitively. Never reference A's Domain/Application/Infrastructure/Presentation.

5. **Handler** in `B.Presentation/<Area>/`, `internal sealed`, name ends with `Handler` (module ArchitectureTests check
   `sealed` + suffix). Translate the event into a B command and throw on failure so the inbox job retries:

   ```csharp
   internal sealed class ArticlePublishedIntegrationEventHandler(ISender sender)
       : IntegrationEventHandler<ArticlePublishedIntegrationEvent>
   {
       public override async Task Handle(ArticlePublishedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
       {
           Result result = await sender.Send(new RecordArticleCommand(integrationEvent.ArticleId, integrationEvent.Title), cancellationToken);
           if (result.IsFailure)
           {
               throw new SilverbridgeWebException(nameof(RecordArticleCommand), result.Error);
           }
       }
   }
   ```

   `AddIntegrationEventHandlers()` in `B.Infrastructure/<B>Module.cs` scans the **Presentation** assembly and decorates each
   handler with `IdempotentIntegrationEventHandler<T>`, which records `(inbox_message_id, handler name)` in
   `<schema>.inbox_message_consumers` after success.

6. **Register the consumer** — this is the step that's easy to miss. In `B.Infrastructure/<B>Module.cs`:

   ```csharp
   services.AddScoped<IIntegrationEventConsumer<ArticlePublishedIntegrationEvent>, IntegrationEventConsumer<ArticlePublishedIntegrationEvent>>();
   ```

   (News puts it in `AddConsumers()`; Payments, Ticketing and Attendance have equivalent lists.) Without it, `EventBus`
   finds no consumer for B and the event silently goes nowhere. B must already have `Inbox/` infrastructure
   (`IntegrationEventConsumer`, `ProcessInboxJob`, `ConfigureProcessInboxJob`, `InboxOptions` bound to `<B>:Inbox`) and
   inbox tables; Matches, for example, has none.

7. **Make the effect idempotent.** The decorator only skips handlers that already *completed*; a crash between
   the work and the bookkeeping replays it. Make B's command a no-op when the effect already exists — e.g.
   `CreateMatchReportFromCompletionCommandHandler` returns success if a report for that source match exists, backed by a
   unique index. Prefer `ON CONFLICT DO NOTHING` / existence checks keyed on the event's business id.

8. **Architecture tests.** Every module test in `test/SilverbridgeWeb.ArchitectureTests/Layers/ModuleTests.cs` lists which
   `*.IntegrationEvents` namespaces the module may use. If B's list does not include A's namespace (Payments' list only has
   Users), add it. For a brand-new publisher module, add `<A>Namespace` / `<A>IntegrationEventsNamespace` constants to
   `test/SilverbridgeWeb.ArchitectureTests/Abstractions/BaseTest.cs` and to every module's lists.

9. **Docs**: update the cross-module event map in `docs/architecture/messaging.md` and both modules' `docs/modules/<module>.md`.

## Verify

```bash
dotnet build
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
dotnet test --project src/Backend/Modules/<A>/test/SilverbridgeWeb.Modules.<A>.ArchitectureTests
dotnet test --project src/Backend/Modules/<B>/test/SilverbridgeWeb.Modules.<B>.ArchitectureTests
# If B has integration tests (Docker running), add/extend an inbox test like News' MatchCompletedInboxPostgreSqlTests:
dotnet test --project src/Backend/Modules/<B>/test/SilverbridgeWeb.Modules.<B>.IntegrationTests
```

End to end: `aspire start`, trigger the publishing command, then `aspire otel logs silverbridgeweb-api` and check
`<schema>.outbox_messages` / `<schema>.inbox_messages` (`processed_on_utc`, `error`) in pgAdmin on http://localhost:5050.

## Common mistakes

- Forgetting the `AddScoped<IIntegrationEventConsumer<T>, IntegrationEventConsumer<T>>()` line — nothing fails, nothing happens.
- Putting the integration event handler in B.Application or B.Infrastructure — only the Presentation assembly is scanned.
- Creating a new id (`Guid.NewGuid()`) for the integration event instead of reusing `domainEvent.Id` — retries then bypass inbox de-duplication.
- Renaming/moving an integration event (or domain event) class while messages are pending: outbox/inbox rows are stored
  with `TypeNameHandling.All` (full type name), so old rows can no longer be deserialised. Add a new type instead.
- Non-idempotent side effects (inserting without a uniqueness guard, sending duplicate emails).
- Swallowing failures in a handler — throw `SilverbridgeWebException` so the job records `error` and retries.
- Inbox inserts in most modules have no `ON CONFLICT`; Payments' `IntegrationEventConsumer` uses `ON CONFLICT (id) DO NOTHING`
  because redelivery to an existing inbox row is expected. Follow Payments when writing a new consumer module.
