# Matches module

## Purpose / bounded context

Captures completed-match results pushed by **Team Tally** webhooks. Each verified `match.completed` webhook is stored once, as an immutable `MatchCompletion` that keeps the original JSON. A `MatchCompletedIntegrationEvent` is then published, and News turns it into a draft match report. Matches has no read endpoints.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Matches.Domain`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Domain) |
| Application | [`SilverbridgeWeb.Modules.Matches.Application`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.Matches.Infrastructure`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure) (composition root: [`MatchesModule.cs`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/MatchesModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Matches.Presentation`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Presentation) (webhook endpoint, signature verifier, payload parser) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Matches.IntegrationEvents`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`MatchCompletion`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Domain/Matches/MatchCompletion.cs) | `Id` (ULID), `ProviderEventId`, `ProviderMatchId`, `EventType`, `ApiVersion`, timestamps, sport/competition/stage/venue, team and opponent goals/points/total/display, `Result`, `Summary?`, `LiveUrl?`, `OriginalJson` | Created only from a [`MatchCompletionSnapshot`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Domain/Matches/MatchCompletionSnapshot.cs). It has no mutators. | `MatchCompletedDomainEvent` (raised in the constructor, with the snapshot) |

[`MatchCompletionCaptureOutcome`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Domain/Matches/MatchCompletionCaptureOutcome.cs): `Captured`, `AlreadyCaptured`, `EventIdConflict`.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| POST | `matches/webhooks/team-tally` | `AllowAnonymous`. Authenticated instead by the HMAC header `TeamTally-Signature`. | `CaptureMatchCompletionCommand` | `"Matches"` (string literal, there is no `Tags.cs`) |

Source: [`TeamTallyWebhook.cs`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Presentation/TeamTallyWebhook.cs). Responses:

| Situation | Response |
|---|---|
| Body larger than 1 MiB | 413 |
| Bad or missing signature, or timestamp outside ±5 minutes | 401 |
| Invalid UTF-8, invalid JSON or wrong payload shape | 400 |
| `ping` | 200 |
| Any other event type except `match.completed` | 200, ignored |
| Duplicate match | 200 |
| `ProviderEventId` reused for a different match | 409 problem |

The API is private. External calls arrive through the WebUI relay at `/webhooks/team-tally` ([`TeamTallyWebhookRelay`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/TeamTallyWebhookRelay.cs)).

## Commands & queries

| Type | Name | Notes |
|---|---|---|
| Command | [`CaptureMatchCompletionCommand`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Application/Matches/CaptureMatchCompletion/CaptureMatchCompletionCommand.cs) → `MatchCompletionCaptureOutcome` | The validator requires `EventType == "match.completed"`, `Status == "completed"`, non-negative scores and maximum lengths that match the DB columns |

There are no queries.

## Events published

| Integration event | Raised from | Published by | Consumers |
|---|---|---|---|
| [`MatchCompletedIntegrationEvent`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.IntegrationEvents/MatchCompletedIntegrationEvent.cs) (`CompletionId`, `MatchCompletedSnapshot`) | `MatchCompletedDomainEvent` | [`MatchCompletedDomainEventHandler`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Application/Matches/CaptureMatchCompletion/MatchCompletedDomainEventHandler.cs) | News |

## Events consumed

None. The module has no inbox.

## Persistence

- Schema: `matches` ([`Schemas.cs`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Database/Schemas.cs)).
- DbContext: [`MatchesDbContext`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Database/MatchesDbContext.cs). It maps only the outbox tables, not the inbox tables.
- Tables: `match_completions`, `outbox_messages`, `outbox_message_consumers`.
- Unique indexes: `ux_match_completions_provider_match_id` and `ux_match_completions_provider_event_id`.
- `outbox_messages` has three extra shadow columns: `attempt_count`, `next_attempt_on_utc` and `exhausted_on_utc`.
- Migrations: only `20261011205157_CreateMatchCompletions`.

## Configuration

| Key | `modules.matches.json` | `.Development.json` | Source |
|---|---|---|---|
| `Matches:Outbox:IntervalInSeconds` / `BatchSize` | 10 / 20 | 10 / 20 | JSON, bound to [`MatchesOutboxOptions`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Outbox/MatchesOutboxOptions.cs) |
| `TeamTally:WebhookSigningSecret` | None | None | AppHost env `TeamTally__WebhookSigningSecret`, from parameter `team-tally-webhook-signing-secret` (secret). **`ValidateOnStart`**, so the API does not start without it. |

The outbox retry policy is **hard-coded** in [`ProcessOutboxJob`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Outbox/ProcessOutboxJob.cs) and is not configurable. It allows at most 5 attempts, with a backoff of `10s × 2^(attempt-1)`, after which the message is marked exhausted.

## External integrations

Team Tally webhooks. See [docs/integrations/team-tally.md](../integrations/team-tally.md).

- [`TeamTallySignatureVerifier`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Presentation/TeamTallySignatureVerifier.cs): the header format is `t=<unix>,v1=<sig>[,v1=...]`, where each signature is HMAC-SHA256 of `"{t}.{body}"`, encoded as 64-character hex or base64. The timestamp tolerance is ±5 minutes, and signatures are compared in constant time.
- [`TeamTallyWebhookPayloadParser`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Presentation/TeamTallyWebhookPayloadParser.cs): parses the envelope `id/type/api_version/created_at` and `data.match.{id,status,sport,competition,stage,ended_at,venue,team,opponent,result,summary,live_url}`. Scores are read from `goals/points/total/score`.

## WebUI usage

No API client calls this module. The WebUI only relays the webhook through `TeamTallyWebhookRelay`.

## Tests

| Project | Kind | Run |
|---|---|---|
| [`SilverbridgeWeb.Modules.Matches.ArchitectureTests`](../../src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.ArchitectureTests) | Layer rules | `dotnet test --project src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.ArchitectureTests` |
| [`SilverbridgeWeb.Modules.Matches.UnitTests`](../../src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.UnitTests) | Validator, signature verifier, payload parser | `dotnet test --project src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.UnitTests` |
| [`SilverbridgeWeb.Modules.Matches.IntegrationTests`](../../src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.IntegrationTests) | `TeamTallyWebhookPostgreSqlTests` (Testcontainers, **Docker required**) | `dotnet test --project src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.IntegrationTests` |

## Gotchas

- **Two-level idempotency:**
  - A redelivery of the same match, by `ProviderMatchId`, returns `AlreadyCaptured` and 200. It raises no new event.
  - Reusing an event id for a *different* match returns `EventIdConflict` and 409.
  - Unique-violation races are recovered in [`MatchCompletionRepository`](../../src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Infrastructure/Matches/MatchCompletionRepository.cs).
- The signature is verified over the **raw bytes** before parsing. Do not re-serialise the body anywhere along the relay path.
- `ReceivedAtUtc` is the server's `IDateTimeProvider.UtcNow`, and it is also the domain event's `OccurredOnUtc`.
- The domain event id uses `Guid.NewGuid()`, while the entity id is a ULID.
- The Presentation project has no `Tags.cs` or `Permissions.cs`, unlike the other modules.
