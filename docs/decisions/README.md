# Architecture decision records

Short records of *why* the architecture looks the way it does. These ADRs were written **retroactively** (November 2026) from the code, README and git history. Where the original rationale isn't written down anywhere, the text says it is *inferred*.

Format: **Status**, **Context**, **Decision**, **Consequences**. To add one, copy the shape of an existing ADR, take the next number, and add it to the table. Don't rewrite an accepted ADR. Supersede it with a new one and set the old one's status to `Superseded by NNNN`.

| ADR | Title | Status |
|---|---|---|
| [0001](0001-modular-monolith.md) | Modular monolith | Accepted |
| [0002](0002-custom-dispatcher-not-mediatr.md) | Custom CQRS dispatcher and event bus instead of MediatR/MassTransit | Accepted |
| [0003](0003-ulid-identifiers.md) | ULID identifiers stored as `Guid` | Accepted |
| [0004](0004-schema-per-module.md) | One PostgreSQL schema per module | Accepted |
| [0005](0005-per-module-outbox-inbox-idempotency.md) | Per-module outbox/inbox with idempotent handlers | Accepted |
| [0006](0006-migrator-runs-migrations.md) | A separate migrator applies migrations | Accepted |
| [0007](0007-webui-relays-webhooks.md) | The WebUI relays external webhooks to the private API | Accepted |
| [0008](0008-dokploy-vps-deployment.md) | Deploy to VPSs with Dokploy, keeping Aspire as the model | Accepted |
