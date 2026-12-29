# Module reference

There is one page per backend module in `src/Backend/Modules/<Name>/`. Each page covers the module's domain model, endpoints, commands and queries, integration events, persistence, configuration, tests and gotchas. For the patterns all modules share, see [../architecture/modules.md](../architecture/modules.md) (module anatomy) and [../architecture/messaging.md](../architecture/messaging.md) (outbox and inbox messaging).

| Module | Purpose | DB schema | Publishes (integration events) | Consumes (from) |
|---|---|---|---|---|
| [Attendance](attendance.md) | Ticket check-in against local copies of attendees, events and tickets | `attendance` | None | `UserRegistered`, `UserProfileUpdated` (Users); `EventPublished` (Events); `TicketIssued` (Ticketing) |
| [Bookings](bookings.md) | Facility bookings, one-off or recurring, with approval and overlap protection | `bookings` | None | None |
| [Coaching](coaching.md) | Library of drills (with a drawing board) and resources for coaches, approved by the Coaching Officer | `coaching` | None | None |
| [Events](events.md) | Event categories, events and ticket types; draft → publish | `events` | `EventPublished`, `TicketTypePriceChanged` (`EventRescheduled` is defined but never published) | None |
| [Foireann](foireann.md) | Cached read-only proxy over the Foireann (GAA) Open Data API | None (Redis cache only) | None | None |
| [Matches](matches.md) | Captures Team Tally `match.completed` webhooks idempotently | `matches` | `MatchCompleted` | None |
| [News](news.md) | Articles, categories and media in Blob storage; draft match reports created automatically | `news` | `ArticlePublished` (no consumers yet) | `MatchCompleted` (Matches) |
| [Payments](payments.md) | Stripe Checkout payments, subscriptions and refunds, with a webhook inbox and reconciliation | `payments` | `PaymentSucceeded/Failed/Expired/Refunded/RefundFailed`, `SubscriptionActivated/Cancelled/PaymentSucceeded/PaymentFailed` (no consumers yet) | `UserRegistered`, `UserProfileUpdated` (Users); `PaymentRequested`, `PaymentRequestCancelled`, `RefundRequested`, `SubscriptionCancellationRequested` (any requesting module; none publishes them yet) |
| [Social](social.md) | AI drafts of social media posts, with editing and approval. Publishes nothing. | `social` | None | None |
| [Ticketing](ticketing.md) | Carts, orders (fake payment) and ticket issuing | `ticketing` | `TicketIssued`, `OrderCreated`, `TicketArchived`, `TicketTypeSoldOut` | `UserRegistered`, `UserProfileUpdated` (Users); `EventPublished`, `TicketTypePriceChanged` (Events) |
| [Users](users.md) | Users, roles and permissions synced from Clerk; source of the permission claims | `users` | `UserRegistered`, `UserProfileUpdated` | None |

Event names drop the `IntegrationEvent` suffix. Every module with a schema uses the single `silverbridgeDb` PostgreSQL database. The migrator applies the migrations, and the API never does (see [../architecture/persistence.md](../architecture/persistence.md)).
