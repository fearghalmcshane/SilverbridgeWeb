# Payments module

## Purpose / bounded context

A generic payment service that uses **Stripe Checkout**. Other modules ask for money by publishing a `PaymentRequestedIntegrationEvent` with a payment request id they generate themselves. The payer then pays through a hosted checkout session. Payments tracks one-off payments, monthly subscriptions and refunds, and publishes the outcomes back as integration events. Stripe webhooks are verified, stored in a dedicated inbox and applied asynchronously. A reconciliation job covers webhooks that never arrive.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Payments.Domain`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain) |
| Application | [`SilverbridgeWeb.Modules.Payments.Application`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Application). It depends on the abstractions `IPaymentProvider`, `IProviderWebhookVerifier` and `IProviderWebhookInbox`, not on Stripe types. |
| Infrastructure | [`SilverbridgeWeb.Modules.Payments.Infrastructure`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure) (composition root: [`PaymentsModule.cs`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/PaymentsModule.cs); Stripe code in [`StripeIntegration/`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/StripeIntegration)) |
| Presentation | [`SilverbridgeWeb.Modules.Payments.Presentation`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Payments.IntegrationEvents`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`PaymentRequest`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain/PaymentRequests/PaymentRequest.cs) (aggregate) | `Id` (supplied by the requester), `PayerUserId`, `Source`, `SourceReference`, `Description`, `Kind`, `Currency`, `AmountMinor` (sum of the lines), `AmountRefundedMinor`, `Status`, `Provider*Id`s, `CheckoutUrl`, `CheckoutExpiresAtUtc`, `Lines`, `Refunds` | `GBP` only ([`Currencies`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain/Currencies.cs)). At least one line, each with quantity and unit amount above 0. The status transitions are guarded, and repeating a transition does nothing. Refunds are allowed only on a `OneOff` request that has `Succeeded` and has a payment intent. A refund cannot exceed `RefundableAmountMinor`. | `PaymentRequestSucceededDomainEvent`, `PaymentRequestFailedDomainEvent`, `PaymentRequestExpiredDomainEvent`, `PaymentRefundedDomainEvent`, `PaymentRefundFailedDomainEvent` |
| [`Refund`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain/PaymentRequests/Refund.cs) | `Id` (= idempotency key), `AmountMinor`, `Status`, `ProviderRefundId?` | `Pending` → `Succeeded` or `Failed`. A refund can still fail after it succeeded; the amount is then reversed. | Raised through `PaymentRequest` |
| [`Subscription`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain/Subscriptions/Subscription.cs) (aggregate) | `Id` (= `PaymentRequest.Id`), `ProviderSubscriptionId` (unique), `Status`, `CurrentPeriodEndUtc`, `StatusAsOfUtc`, `Payments` | Only `MonthlySubscription` requests can start one. Out-of-order status updates (older `asOfUtc`) are ignored, and `Cancelled` is final. A failed invoice can later succeed. | `SubscriptionActivatedDomainEvent`, `SubscriptionCancelledDomainEvent`, `SubscriptionPaymentSucceededDomainEvent`, `SubscriptionPaymentFailedDomainEvent` |
| [`Payer`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Domain/Payers/Payer.cs) | `Id` (= Users `UserId`), `Email`, names, `ProviderCustomerId?` | Local copy of a user | None |

Enums:

| Enum | Values |
|---|---|
| `PaymentRequestStatus` | `Pending`, `AwaitingPayment`, `Processing`, `Succeeded`, `Failed`, `Expired`, `Cancelled`, `Refunded` |
| `PaymentRequestKind` | `OneOff`, `MonthlySubscription` |
| `SubscriptionStatus` | `Incomplete`, `Active`, `PastDue`, `Cancelled` |
| `RefundStatus` | `Pending`, `Succeeded`, `Failed` |

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `payments?status&search&page=1&pageSize=25` | `payments:read` | `GetPaymentsQuery` | `Payments` |
| GET | `payments/me` | `RequireAuthorization()` | `GetMyPaymentsQuery(currentUser)` | `Payments` |
| GET | `payments/{id:guid}` | `RequireAuthorization()`. Owner only, unless the caller has `payments:read`. | `GetPaymentRequestQuery` | `Payments` |
| POST | `payments/{id:guid}/checkout` | `RequireAuthorization()`. Owner only. | `StartCheckoutCommand` → `{ redirectUrl }` | `Payments` |
| POST | `payments/{id:guid}/refunds` | `payments:refund` | `RefundPaymentCommand` (body: `RefundId`, `AmountMinor?`, `Reason`) | `Payments` |
| POST | `payments/subscriptions/{id:guid}/cancel` | `RequireAuthorization()`. Own subscription, or anyone's with `payments:manage`. | `CancelSubscriptionCommand` → 204 | `Subscriptions` |
| POST | `payments/billing-portal` | `RequireAuthorization()` | `CreateBillingPortalSessionCommand` → `{ redirectUrl }` | `Subscriptions` |
| POST | `payments/webhooks/stripe` | `AllowAnonymous`. Verified by the `Stripe-Signature` header. | `ReceiveProviderWebhookCommand` | `Payments` |
| POST | `payments/dev/requests` | `RequireAuthorization()`, and **mapped only in Development** | Publishes `PaymentRequestedIntegrationEvent` directly | `Payments` |

Sources: [`Presentation/`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation). The Stripe webhook body limit is 1 MiB, and the body must be valid UTF-8; otherwise the endpoint returns 413 or 400. A failed verification returns 400. The public route is the WebUI relay `/webhooks/stripe` ([`StripeWebhookRelay`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/StripeWebhookRelay.cs)).

## Commands & queries

- **Commands:**
  - `CreatePaymentRequestCommand`: does nothing if the id already exists.
  - `CancelPaymentRequestCommand`: expires any open Stripe session first.
  - `StartCheckoutCommand`: reuses an open session that has at least 2 minutes left. A new session lasts 30 minutes, and a Stripe customer is created if needed.
  - `RefundPaymentCommand`: calls Stripe first, using the caller's `RefundId` as the idempotency key.
  - `CancelSubscriptionCommand`, `CreateBillingPortalSessionCommand`, `CreatePayerCommand`, `UpdatePayerCommand`.
  - `ReceiveProviderWebhookCommand`: verifies the webhook and inserts it into `provider_webhook_events`.
  - `ApplyProviderEventCommand`: applies a parsed Stripe event.
  - `ReconcilePendingPaymentsCommand`.
- **Queries:** `GetPaymentsQuery` (with validator), `GetMyPaymentsQuery`, `GetPaymentRequestQuery`.
- **Background jobs** (Quartz, `[DisallowConcurrentExecution]`):
  - [`ProcessProviderWebhooksJob`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/Webhooks/ProcessProviderWebhooksJob.cs): takes webhook rows with `FOR UPDATE SKIP LOCKED`. It retries `NotFound`/`Failure` errors with a backoff of `15s × 2^(n-1)`, capped at 1 hour, up to `MaxAttempts`. Other errors are recorded as rejected.
  - [`ReconcilePendingPaymentsJob`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/Reconciliation/ReconcilePendingPaymentsJob.cs): polls Stripe for unsettled requests older than a 10-minute webhook grace period.

## Events published

All of these are published from Application domain event handlers in [`PaymentRequests/PublishOutcomes`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Application/PaymentRequests/PublishOutcomes), [`Refunds/RefundPayment`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Application/Refunds/RefundPayment) and [`Subscriptions/PublishOutcomes`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Application/Subscriptions/PublishOutcomes). They carry `Source` and `SourceReference`, so the requester can route each one. **No module consumes them yet.**

| Integration event | Raised from (domain event) | Handler |
|---|---|---|
| `PaymentSucceededIntegrationEvent` | `PaymentRequestSucceededDomainEvent` | `PaymentRequestSucceededDomainEventHandler` |
| `PaymentFailedIntegrationEvent` | `PaymentRequestFailedDomainEvent` | `PaymentRequestFailedDomainEventHandler` |
| `PaymentExpiredIntegrationEvent` | `PaymentRequestExpiredDomainEvent` | `PaymentRequestExpiredDomainEventHandler` |
| `PaymentRefundedIntegrationEvent` | `PaymentRefundedDomainEvent` | `PaymentRefundedDomainEventHandler` |
| `PaymentRefundFailedIntegrationEvent` | `PaymentRefundFailedDomainEvent` | `PaymentRefundFailedDomainEventHandler` |
| `SubscriptionActivatedIntegrationEvent` | `SubscriptionActivatedDomainEvent` | `SubscriptionActivatedDomainEventHandler` |
| `SubscriptionCancelledIntegrationEvent` | `SubscriptionCancelledDomainEvent` | `SubscriptionCancelledDomainEventHandler` |
| `SubscriptionPaymentSucceededIntegrationEvent` | `SubscriptionPaymentSucceededDomainEvent` | `SubscriptionPaymentSucceededDomainEventHandler` |
| `SubscriptionPaymentFailedIntegrationEvent` | `SubscriptionPaymentFailedDomainEvent` | `SubscriptionPaymentFailedDomainEventHandler` |

The project also defines four **inbound request** events that other modules publish for Payments to consume (see below): `PaymentRequestedIntegrationEvent`, `PaymentRequestCancelledIntegrationEvent`, `RefundRequestedIntegrationEvent` and `SubscriptionCancellationRequestedIntegrationEvent`. Shared models: `PaymentKind`, `PaymentLineModel`.

## Events consumed

| Integration event | Publisher | Handler (Presentation) | Dispatches |
|---|---|---|---|
| `UserRegisteredIntegrationEvent` | Users | [`Payers/UserRegisteredIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/Payers/UserRegisteredIntegrationEventHandler.cs) | `CreatePayerCommand` |
| `UserProfileUpdatedIntegrationEvent` | Users | [`Payers/UserProfileUpdatedIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/Payers/UserProfileUpdatedIntegrationEventHandler.cs) | `UpdatePayerCommand` |
| `PaymentRequestedIntegrationEvent` | Any requesting module. Only the dev endpoint and the tests publish it today. | [`PaymentRequestedIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/PaymentRequests/PaymentRequestedIntegrationEventHandler.cs) | `CreatePaymentRequestCommand` |
| `PaymentRequestCancelledIntegrationEvent` | Any requesting module. None publishes it yet. | [`PaymentRequestCancelledIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/PaymentRequests/PaymentRequestCancelledIntegrationEventHandler.cs) | `CancelPaymentRequestCommand`. A `Conflict` error is logged and ignored. |
| `RefundRequestedIntegrationEvent` | Any requesting module. None publishes it yet. | [`RefundRequestedIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/Refunds/RefundRequestedIntegrationEventHandler.cs) | `RefundPaymentCommand` with `RefundId = integrationEvent.Id`. `Conflict`/`Problem` errors are logged and ignored. |
| `SubscriptionCancellationRequestedIntegrationEvent` | Any requesting module. None publishes it yet. | [`SubscriptionCancellationRequestedIntegrationEventHandler`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/Subscriptions/SubscriptionCancellationRequestedIntegrationEventHandler.cs) | `CancelSubscriptionCommand(RequestingUserId: null)` |

## Persistence

- Schema: `payments` ([`Schemas.cs`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/Database/Schemas.cs)).
- DbContext: [`PaymentsDbContext`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/Database/PaymentsDbContext.cs).
- Tables: `payment_requests`, `payment_request_lines`, `refunds`, `subscriptions`, `subscription_payments`, `payers`, `provider_webhook_events`, plus the outbox and inbox tables.
- Notable indexes:

  | Table | Index |
  |---|---|
  | `refunds` | Unique on `provider_refund_id` |
  | `subscriptions` | Unique on `provider_subscription_id` |
  | `subscription_payments` | Unique on `(subscription_id, provider_invoice_id)` |
  | `payment_requests` | `(source, source_reference)` and `(status, updated_at_utc)` |

- Migrations: `20261029162855_InitialPayments`, `20261030001129_AddSubscriptionStatusAsOf`.

## Configuration

Bound to [`PaymentsOptions`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/PaymentsOptions.cs) (section `Payments`), apart from the outbox and inbox options.

| Key | `modules.payments.json` | `.Development.json` | Source |
|---|---|---|---|
| `Payments:Outbox:IntervalInSeconds` / `BatchSize` | 2 / 50 | 2 / 20 | JSON |
| `Payments:Inbox:IntervalInSeconds` / `BatchSize` | 2 / 50 | 2 / 20 | JSON |
| `Payments:Webhooks:IntervalInSeconds` / `BatchSize` / `MaxAttempts` | 5 / 20 / 10 | 5 / 20 / 10 | JSON |
| `Payments:Reconciliation:IntervalInMinutes` / `BatchSize` | 15 / 50 | 5 / 20 | JSON |
| `Payments:Stripe:SecretKey` | None | None | AppHost env `Payments__Stripe__SecretKey`, from parameter `stripe-secret-key` |
| `Payments:Stripe:WebhookSigningSecret` | None | None | AppHost env `Payments__Stripe__WebhookSigningSecret`, from parameter `stripe-webhook-signing-secret` |
| `Payments:PublicBaseUrl` | None | None | AppHost: `https://{webui-custom-domain}` when publishing, otherwise the WebUI `https` endpoint |

The two Stripe keys and an absolute `PublicBaseUrl` are checked with **`ValidateOnStart`**, so the API fails to start without them.

## External integrations

Stripe. See [docs/integrations/stripe.md](../integrations/stripe.md).

- [`StripePaymentProvider`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/StripeIntegration/StripePaymentProvider.cs) handles Checkout sessions, customers, refunds, subscription cancellation and the billing portal. It sends Stripe idempotency keys `customer-{userId}`, `checkout-{id}-{expiryTicks}` and `refund-{refundId}`.
- Return URLs are `{PublicBaseUrl}/payments/{id}` (success goes to `/complete`), and the billing portal returns to `account/payments`.
- [`StripeWebhookVerifier`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/StripeIntegration/StripeWebhookVerifier.cs) uses a 300-second tolerance.
- [`StripeWebhookEventParser`](../../src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Infrastructure/StripeIntegration/StripeWebhookEventParser.cs) handles these event types:
  - `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `checkout.session.async_payment_failed`, `checkout.session.expired`
  - `refund.created`, `refund.updated`, `refund.failed`
  - `customer.subscription.created`, `customer.subscription.updated`, `customer.subscription.deleted`
  - `invoice.paid`, `invoice.payment_failed`

## WebUI usage

[`PaymentsApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/PaymentsApiClient.cs) calls `GET payments`, `GET payments/me`, `GET payments/{id}`, `POST .../checkout`, `POST .../refunds`, `POST payments/billing-portal` and `POST payments/subscriptions/{id}/cancel`. The permissions are mirrored in [`AppPermissions.cs`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Authorization/AppPermissions.cs).

## Tests

| Project | Kind | Run |
|---|---|---|
| [`SilverbridgeWeb.Modules.Payments.ArchitectureTests`](../../src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.ArchitectureTests) | Layer rules | `dotnet test --project src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.ArchitectureTests` |
| [`SilverbridgeWeb.Modules.Payments.UnitTests`](../../src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.UnitTests) | `PaymentRequest`, `Subscription`, validator, Stripe webhook and checkout snapshot | `dotnet test --project src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.UnitTests` |
| [`SilverbridgeWeb.Modules.Payments.IntegrationTests`](../../src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.IntegrationTests) | `PaymentsFlowPostgreSqlTests` with a fake provider (Testcontainers, **Docker required**) | `dotnet test --project src/Backend/Modules/Payments/test/SilverbridgeWeb.Modules.Payments.IntegrationTests` |

## Gotchas

- **The requester owns the ids.** `PaymentRequestId` comes from the publishing module, so creating the same request twice does nothing. A subscription's `Id` is the payment request id.
- **Amounts are `long` minor units** (pence), and only GBP is supported.
- Webhooks are acknowledged only after they are verified and stored. `provider_webhook_events.id` (the Stripe event id) with `ON CONFLICT DO NOTHING` deduplicates them, and they are applied later by the job, never inline.
- A payment request or subscription belonging to someone else is reported as `NotFound`, not 403, so ids cannot be probed.
- Refunds are idempotent on the caller-supplied `RefundId`. For `RefundRequestedIntegrationEvent` this is the integration event's id.
- `Payer` rows exist only for users registered after Payments was added. The code falls back to the latest subscription's Stripe customer.
- The dev endpoint `payments/dev/requests` uses `Guid.NewGuid()` for the integration event id, and ULIDs for the request id.
