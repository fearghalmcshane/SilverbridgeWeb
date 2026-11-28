# Ticketing module

## Purpose / bounded context

Ticket sales for published events. Ticketing keeps local copies of customers (from Users) and of events and ticket types (from Events). It manages a per-customer cart in the distributed cache, and orders with a **fake** payment. Tickets are issued asynchronously after an order is created, and each issued ticket is published to Attendance.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Ticketing.Domain`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain) |
| Application | [`SilverbridgeWeb.Modules.Ticketing.Application`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application) (also holds `CartService`) |
| Infrastructure | [`SilverbridgeWeb.Modules.Ticketing.Infrastructure`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Infrastructure) (composition root: [`TicketingModule.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Infrastructure/TicketingModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Ticketing.Presentation`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Ticketing.IntegrationEvents`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`Customer`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Customers/Customer.cs) | `Id` (= Users `UserId`), `Email`, names | Local copy of a user | None |
| [`Event`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Events/Event.cs) | `Id` (= Events `EventId`), title, location, times, `Canceled` | `Cancel()` does nothing if the event is already cancelled | `EventRescheduledDomainEvent`, `EventCanceledDomainEvent`, `EventPaymentsRefundedDomainEvent`, `EventTicketsArchivedDomainEvent` |
| [`TicketType`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Events/TicketType.cs) | `Id` (= Events id), `EventId`, `Price`, `Currency`, `Quantity`, `AvailableQuantity` | `UpdateQuantity` fails if not enough tickets are available. Reaching 0 raises sold-out. | `TicketTypeSoldOutDomainEvent` |
| [`Order`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Orders/Order.cs) | `Id`, `CustomerId`, `Status`, `TotalPrice`, `Currency`, `TicketsIssued`, `OrderItems` | `IssueTickets()` succeeds only once | `OrderCreatedDomainEvent`, `OrderTicketsIssuedDomainEvent` |
| [`Payment`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Payments/Payment.cs) | `Id`, `OrderId`, `TransactionId` (unique), `Amount`, `AmountRefunded?` | A refund cannot exceed the amount paid | `PaymentCreatedDomainEvent`, `PaymentRefundedDomainEvent`, `PaymentPartiallyRefundedDomainEvent` |
| [`Ticket`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Domain/Tickets/Ticket.cs) | `Id`, `CustomerId`, `OrderId`, `EventId`, `TicketTypeId`, `Code` (`tc_{ULID}`, unique), `Archived` | `Archive()` does nothing if the ticket is already archived | `TicketCreatedDomainEvent`, `TicketArchivedDomainEvent` |

`OrderStatus`: `Pending`, `Paid`, `Refunded`, `Canceled`. Only `Pending` is ever set. The cart ([`Cart`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Carts/Cart.cs) and [`CartService`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Carts/CartService.cs)) is not persisted in the database. It is cached under `carts:{customerId}` with a 20-minute expiry.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `carts` | `carts:read` | `GetCartQuery(currentCustomer)` | `Carts` |
| PUT | `carts/add` | `carts:add` | `AddItemToCartCommand(request.CustomerId, …)` | `Carts` |
| PUT | `carts/remove` | `carts:remove` | `RemoveItemFromCartCommand(currentCustomer, …)` → 204 | `Carts` |
| DELETE | `carts` | `carts:remove` | `ClearCartCommand(currentCustomer)` | `Carts` |
| GET | `orders/{id}` | `orders:read` | `GetOrderQuery` | `Orders` |
| GET | `tickets/{id}` | `tickets:read` | `GetTicketQuery` | `Tickets` |
| GET | `tickets/code/{code}` | `tickets:read` | `GetTicketByCodeQuery` | `Tickets` |
| GET | `tickets/order/{orderId}` | `tickets:read` | `GetTicketsForOrderQuery` | `Tickets` |

Sources: [`Presentation/`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation). `orders:create` is declared in `Permissions.cs` but **no endpoint creates an order**.

## Commands & queries

- **Commands used by endpoints:** `AddItemToCartCommand`, `RemoveItemFromCartCommand`, `ClearCartCommand`.
- **Commands used by consumers:** `CreateCustomerCommand`, `UpdateCustomerCommand`, `CreateEventCommand` (the event with its ticket types), `UpdateTicketTypePriceCommand`.
- **Commands used by domain event handlers:** `CreateTicketBatchCommand`, `ArchiveTicketsForEventCommand`, `RefundPaymentsForEventCommand`.
- **Commands with no caller:** `CreateOrderCommand`, `CancelEventCommand`, `RescheduleEventCommand`, `RefundPaymentCommand`.
  - [`CreateOrderCommandHandler`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Orders/CreateOrder/CreateOrderCommandHandler.cs) runs in a DB transaction and takes a pessimistic lock on each ticket type (`GetWithLockAsync`). It charges the fake `IPaymentService` and clears the cart.
- **Queries:** `GetCartQuery`, `GetOrderQuery`, `GetOrdersQuery` (no endpoint), `GetTicketQuery`, `GetTicketByCodeQuery`, `GetTicketsForOrderQuery`, `GetCustomerQuery` (no endpoint).

Internal domain event handlers (Application):

| Domain event | Handler | Effect |
|---|---|---|
| `OrderCreatedDomainEvent` | `CreateTicketsDomainEventHandler` | `CreateTicketBatchCommand` |
| `OrderCreatedDomainEvent` | `OrderCreatedDomainEventHandler` | Publishes `OrderCreatedIntegrationEvent` |
| `OrderCreatedDomainEvent` | `SendOrderConfirmationDomainEventHandler` | Placeholder |
| `EventCanceledDomainEvent` | `ArchiveTicketsEventCanceledDomainEventHandler` | Archives the event's tickets |
| `EventCanceledDomainEvent` | `RefundPaymentsEventCanceledDomainEventHandler` | Refunds the event's payments |
| `PaymentRefundedDomainEvent` / `PaymentPartiallyRefundedDomainEvent` | Refund handlers | Call `IPaymentService.RefundAsync` (no-op) |
| `OrderTicketsIssuedDomainEvent` | `OrderTicketsIssuedDomainEventHandler` | Placeholder notification |

## Events published

| Integration event | Raised from | Published by | Consumers |
|---|---|---|---|
| [`TicketIssuedIntegrationEvent`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.IntegrationEvents/TicketIssuedIntegrationEvent.cs) | `TicketCreatedDomainEvent` | [`TicketCreatedDomainEventHandler`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Tickets/CreateTicketBatch/TicketCreatedDomainEventHandler.cs) | Attendance |
| [`OrderCreatedIntegrationEvent`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.IntegrationEvents/OrderCreatedIntegrationEvent.cs) (with `OrderItemModel` list) | `OrderCreatedDomainEvent` | [`OrderCreatedDomainEventHandler`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Orders/CreateOrder/OrderCreatedDomainEventHandler.cs) | None |
| [`TicketArchivedIntegrationEvent`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.IntegrationEvents/TicketArchivedIntegrationEvent.cs) | `TicketArchivedDomainEvent` | [`TicketArchivedDomainEventHandler`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/Tickets/ArchiveTicket/TicketArchivedDomainEventHandler.cs) | None |
| [`TicketTypeSoldOutIntegrationEvent`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.IntegrationEvents/TicketTypeSoldOutIntegrationEvent.cs) | `TicketTypeSoldOutDomainEvent` | [`TicketTypeSoldOutDomainEventHandler`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Application/TicketTypes/TicketTypeSoldOutDomainEventHandler.cs) | None |

## Events consumed

| Integration event | Publisher | Handler (Presentation) | Dispatches |
|---|---|---|---|
| `UserRegisteredIntegrationEvent` | Users | [`Customers/UserRegisteredIntegrationEventConsumer.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation/Customers/UserRegisteredIntegrationEventConsumer.cs) | `CreateCustomerCommand` |
| `UserProfileUpdatedIntegrationEvent` | Users | [`Customers/UserProfileUpdatedIntegrationEventConsumer.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation/Customers/UserProfileUpdatedIntegrationEventConsumer.cs) | `UpdateCustomerCommand` |
| `EventPublishedIntegrationEvent` | Events | [`Events/EventPublishedIntegrationEventConsumer.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation/Events/EventPublishedIntegrationEventConsumer.cs) | `CreateEventCommand` |
| `TicketTypePriceChangedIntegrationEvent` | Events | [`TicketTypes/TicketTypePriceChangedIntegrationEventConsumer.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Presentation/TicketTypes/TicketTypePriceChangedIntegrationEventConsumer.cs) | `UpdateTicketTypePriceCommand` |

## Persistence

- Schema: `ticketing` ([`Schemas.cs`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Infrastructure/Database/Schemas.cs)).
- DbContext: [`TicketingDbContext`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Infrastructure/Database/TicketingDbContext.cs). It also exposes `BeginTransactionAsync`.
- Tables: `customers`, `events`, `ticket_types`, `orders`, `order_items`, `tickets`, `payments`, plus the outbox and inbox tables.
- Unique indexes: `tickets.code` and `payments.transaction_id`.
- Migrations: only `20260107004638_CreateDatabase`.

## Configuration

| Key | `modules.ticketing.json` | `.Development.json` |
|---|---|---|
| `Ticketing:Outbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |
| `Ticketing:Inbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |

The AppHost injects no module-specific environment variables. The cart uses the shared Redis cache through `ICacheService`.

## External integrations

None. [`PaymentService`](../../src/Backend/Modules/Ticketing/SilverbridgeWeb.Modules.Ticketing.Infrastructure/Payments/PaymentService.cs) is a stub that returns a random transaction id. Ticketing is **not** connected to the Payments module.

## WebUI usage

No WebUI API client calls this module.

## Tests

| Project | Run |
|---|---|
| [`SilverbridgeWeb.Modules.Ticketing.ArchitectureTests`](../../src/Backend/Modules/Ticketing/test/SilverbridgeWeb.Modules.Ticketing.ArchitectureTests) | `dotnet test --project src/Backend/Modules/Ticketing/test/SilverbridgeWeb.Modules.Ticketing.ArchitectureTests` |

The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) also checks that Ticketing is isolated from other modules. There are no unit or integration tests.

## Gotchas

- `carts/add` reads `CustomerId` from the **request body**, while the other cart endpoints use the signed-in customer from `ICustomerContext`.
- Order creation, event cancellation and refunds have no entry point. Events does not publish a cancellation integration event, so `CancelEventCommand` and the cancel cascade never run.
- Ticket types are copied once, when the event is published. Later price changes arrive through `TicketTypePriceChangedIntegrationEvent`, but quantity changes and new ticket types never arrive.
- `Order`, `OrderItem`, `Payment` and `Ticket` ids use `Guid.NewGuid()`, which breaks the ULID rule. Timestamps use `DateTime.UtcNow` directly rather than `IDateTimeProvider`.
- Consumer files are named `*Consumer.cs` but contain `*Handler` classes. `GetCustomer/GetCustomerByIdQueryHandler.cs` handles `GetCustomerQuery`.
