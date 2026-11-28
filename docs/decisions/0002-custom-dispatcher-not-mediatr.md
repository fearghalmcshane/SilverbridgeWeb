# 0002: Custom CQRS dispatcher and event bus instead of MediatR/MassTransit

**Status:** Accepted (introduced in PR #188, "187-remove-paid-dependencies", June 2026)

## Context

The application layer originally used MediatR for commands, queries and pipeline behaviours, and MassTransit for the in-process integration event bus. PR #188, titled *remove paid dependencies*, removed both packages from `Directory.Packages.props`. Both libraries moved to commercial licensing for newer versions. *(The licensing reason is inferred from the PR title; the PR body has no further detail.)*

## Decision

Replace them with small in-house abstractions in `Common.Application` and `Common.Infrastructure`:

- `ISender` / `MessageDispatcher` ([Messaging/](../../src/Backend/Common/SilverbridgeWeb.Common.Application/Messaging)) resolves `IRequestHandler<TRequest, TResponse>` and wraps it in `IPipelineBehavior<,>`s, using reflection.
- `ICommand`, `ICommand<T>`, `IQuery<T>` and their handler interfaces keep MediatR-like shapes, so handler code barely changed.
- `IEventBus` / `EventBus` ([Eventbus/](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Eventbus)) publishes in process to every registered `IIntegrationEventConsumer<T>`, which writes to the consuming module's inbox.
- `AddApplication(Assembly[])` scans module Application assemblies for handlers and validators.

## Consequences

- There are no third-party license constraints on the core request pipeline.
- The dispatcher is intentionally minimal: there are no notifications or streaming, and handler and behaviour invocation uses reflection (a small per-call overhead).
- Every module Application assembly must be listed in the API's `AddApplication([...])` call, or its handlers won't be found.
- The event bus is in-process only. Scaling out to multiple API replicas doesn't change delivery, because each consuming module persists events in its inbox. *(Inferred.)*
- Agents and contributors must not add MediatR or MassTransit back. Use `ISender` and `IEventBus`.
