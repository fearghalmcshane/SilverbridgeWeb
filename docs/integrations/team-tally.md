# Team Tally webhooks

Team Tally sends a signed `match.completed` webhook when a match finishes. The **Matches** module stores the completion and publishes `MatchCompletedIntegrationEvent`, and the **News** module turns it into a draft match report.

Code:

- WebUI relay: [TeamTallyWebhookRelay.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/TeamTallyWebhookRelay.cs)
- Matches module: [src/Backend/Modules/Matches](../../src/Backend/Modules/Matches). The Presentation project has `TeamTallyWebhook` (endpoint), `TeamTallySignatureVerifier`, `TeamTallyWebhookPayloadParser` and `TeamTallyWebhookOptions` (`TeamTally:WebhookSigningSecret`). Application has `Matches/CaptureMatchCompletion`.
- News consumer: [MatchCompletedIntegrationEventHandler.cs](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Matches/MatchCompletedIntegrationEventHandler.cs)
- Module reference: [docs/modules/matches.md](../modules/matches.md), [docs/modules/news.md](../modules/news.md)

## Delivery path

Configure Team Tally to POST `match.completed` events to
`https://silverbridgeharps.club/webhooks/team-tally`. The public WebUI forwards the
unchanged payload and `TeamTally-Signature` header to the private API at
`matches/webhooks/team-tally`. The relay does not forward browser credentials or
retry deliveries; Team Tally owns delivery retries. Both hops enforce a 1 MiB
body limit, including requests without a content length.

## Signature contract

The API authenticates the raw body before parsing it. The signature contract is
`TeamTally-Signature: t=<Unix seconds>,v1=<signature>`, where `v1` is a 64-character
hexadecimal HMAC digest (Base64 encoding is also accepted for compatibility).
The signature is HMAC-SHA256 over the UTF-8 timestamp, a literal `.`, and the original body bytes,
using the raw UTF-8 signing secret. Whitespace around comma-separated header
components is accepted. Timestamps must be within five minutes of the
server clock in either direction. JSON reformatting changes the signature.
The JSON event ID is independent of the signature timestamp. An old sample
timestamp must be replaced and signed again when testing a delivery.

## Secret

Set the secret in the AppHost's local user secrets as
`Parameters:team-tally-webhook-signing-secret`; Aspire supplies it only to the API
as `TeamTally__WebhookSigningSecret`. For production, configure the
`ASPIRE_TEAM_TALLY_WEBHOOK_SIGNING_SECRET` GitHub environment secret, which the
deployment workflow passes to Aspire. Never put the value in module JSON files.
Missing configuration fails validation rather than accepting unsigned requests.
Before activating production deliveries, check a real Team Tally signed delivery
against this contract and confirm the provider's retry policy.

## Payload and storage

Completed match payloads contain `data.match`. The `team` and `opponent` objects
each contain flat `goals`, `points`, `total` fields and a display string in `score`.
The Matches module owns `matches.match_completions`. It stores a queryable
snapshot of match metadata and both team/opponent scores, provider IDs/version,
three distinct timestamps (provider event creation, match end, server receipt),
and the original JSON, including extra fields. The **first verified, valid
completion per Team Tally match wins**. Repeated deliveries, even with different
event IDs or changed scores, return success without another row, overwrite, or
event. Reusing an event ID for a different match is a conflict. Compatible
payload versions are accepted without a version-date whitelist.

## Responses

Invalid signatures return 401, malformed completed-match payloads or fields
exceeding storage limits return 400,
oversized requests return 413, and storage failures return a non-success response.
Signed `ping` test events return 200 and are explicitly logged without storing
a match or raising an event. Pings still require a valid, current signature;
the payload's `created_at` is not the signature timestamp. Rejection logs
distinguish a missing/malformed signature, an expired timestamp, and a digest
mismatch, without logging signatures, secrets, or payloads.
Verified unsupported events, including `result.amended`, are logged and
acknowledged without storage. Amendments, local team/coach mapping, player
statistics, and UI are not implemented.

## Integration event

The completion and its domain outbox event commit together before returning 200.
The Matches outbox publishes `MatchCompletedIntegrationEvent` with a stable ID
and typed snapshot, without the original JSON. Delivery is **at-least-once**:
consumers must be idempotent. Adding a subscriber later does not deliver
historical events automatically. Persisted completions are the source for a
future explicit backfill.

## News match reports

The News module consumes `MatchCompletedIntegrationEvent`
through its inbox and creates a **Draft** match report in the *Match Reports*
category for manual review and publishing (there is no auto-publish setting yet).
The author is shown as "Team Tally". The headline, summary, slug and placeholder
content are generated from the result (e.g. "Silverbridge Harps beat Armagh
Harps in Championship Final"). Match details (home/away team, goals, points,
competition, venue and match date) are filled from the snapshot. A venue type
of `away` makes the opponent the home team; `home`, neutral or missing makes the
club the home team. Each report records its source (`TeamTally` plus the provider
match ID) behind a unique index, so redelivered or repeated events for the same
match never create a second report. Earlier completions are not backfilled.

## Outbox retries and replay

Matches-only outbox settings (`IntervalInSeconds`, `BatchSize`) live in `modules.matches.json`. Failed publication
uses persisted exponential backoff and **five total attempts** (a constant in
`ProcessOutboxJob`). Successful
messages get `processed_on_utc`; exhausted messages remain unprocessed with
`exhausted_on_utc` and their latest `error`. Logs identify failed/exhausted message
IDs without logging webhook payloads or secrets. Other modules' outbox
behavior is unchanged (see [messaging.md](../architecture/messaging.md#matches-extended-retry-and-backoff)). Inspect exhausted messages in PostgreSQL:

```sql
SELECT id, attempt_count, exhausted_on_utc, error
FROM matches.outbox_messages
WHERE exhausted_on_utc IS NOT NULL
ORDER BY exhausted_on_utc;
```

After resolving the failure, replay one explicitly identified message:

```sql
UPDATE matches.outbox_messages
SET attempt_count = 0,
    next_attempt_on_utc = NULL,
    exhausted_on_utc = NULL,
    error = NULL
WHERE id = '<message UUID>'
  AND processed_on_utc IS NULL
  AND exhausted_on_utc IS NOT NULL;
```

Keep its original ID/content and successful `matches.outbox_message_consumers`
markers. A crash between publication and committing retry state may cause
redelivery; a database outage may prevent recording an attempt.

## Focused validation

PostgreSQL integration tests require a running Docker engine.

```powershell
dotnet test --project src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.UnitTests
dotnet test --project src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.IntegrationTests
dotnet test --project src\Backend\Modules\Matches\test\SilverbridgeWeb.Modules.Matches.ArchitectureTests
dotnet test --project src\Backend\Modules\News\test\SilverbridgeWeb.Modules.News.IntegrationTests
dotnet test --project src\Frontend\test\SilverbridgeWeb.WebUI.ComponentTests --filter-class "*TeamTallyWebhookRelayTests"
dotnet test --project test\SilverbridgeWeb.ArchitectureTests
```
