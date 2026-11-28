# Silverbridge Web documentation

Reference docs for humans and AI coding agents. Start with the root [AGENTS.md](../AGENTS.md) for the hard rules and commands, then open the page you need. [README.md](../README.md) covers onboarding: prerequisites, getting started and deployment.

## Architecture

| Doc | What it covers |
|---|---|
| [architecture/overview.md](architecture/overview.md) | Runtime topology (AppHost resources), request flow, system and module diagrams |
| [architecture/modules.md](architecture/modules.md) | Module anatomy, layer rules, CQRS dispatcher and pipeline behaviours, `Result`/`Error`, endpoints, authorization, adding a module |
| [architecture/messaging.md](architecture/messaging.md) | Domain events, outbox/inbox, idempotency, delivery semantics, cross-module event map |
| [architecture/persistence.md](architecture/persistence.md) | Schemas, DbContexts, migrations, the migrator |

## Modules

One page per backend module: endpoints, events, configuration.

[attendance](modules/attendance.md) · [bookings](modules/bookings.md) · [events](modules/events.md) · [foireann](modules/foireann.md) · [matches](modules/matches.md) · [news](modules/news.md) · [payments](modules/payments.md) · [ticketing](modules/ticketing.md) · [users](modules/users.md)

## Integrations

| Doc | External system |
|---|---|
| [integrations/clerk.md](integrations/clerk.md) | Clerk authentication, user webhooks and backfill |
| [integrations/team-tally.md](integrations/team-tally.md) | Team Tally `match.completed` webhooks → Matches → News match reports |
| [integrations/stripe.md](integrations/stripe.md) | Stripe Checkout payments, refunds, subscriptions, webhooks |
| [integrations/foireann.md](integrations/foireann.md) | Foireann (GAA) open-data API for competitions and fixtures |
| [integrations/fsl-scoreconnect.md](integrations/fsl-scoreconnect.md) | FSL ScoreConnect live pitchside scoreboard |
| [integrations/blob-storage.md](integrations/blob-storage.md) | Azure Blob storage for news media |

## Frontend, testing and other docs

| Doc | What it covers |
|---|---|
| [frontend/design-system.md](frontend/design-system.md) | MudBlazor theme, shared page components, accessibility rules, club time |
| [testing.md](testing.md) | Test projects, commands, Microsoft Testing Platform filters, CI, which test to write |
| [decisions/](decisions/README.md) | Architecture decision records (ADRs) |
| [glossary.md](glossary.md) | GAA, club and domain terminology |
