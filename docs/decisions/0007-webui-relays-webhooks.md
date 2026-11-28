# 0007: The WebUI relays external webhooks to the private API

**Status:** Accepted (Clerk relay in PR #236, September 2026; Team Tally in PR #255; Stripe in PR #273)

## Context

The API (`silverbridgeweb-api`) has no external endpoint in the AppHost. Only the WebUI (`silverbridgeweb-webui`) is exposed, on the public domain `silverbridgeharps.club`. External providers (Clerk, Team Tally, Stripe) need a public URL to deliver signed webhooks. *(Inferred motivation: keep the API private rather than exposing it only for webhooks.)*

## Decision

The WebUI exposes `POST /webhooks/clerk`, `/webhooks/team-tally` and `/webhooks/stripe`. Each is handled by a relay class in [Services/Webhooks](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks) that:

- forwards the **unchanged raw body** (the Clerk relay streams it; the Team Tally and Stripe relays buffer it up to the limit) and only the provider's signature headers (`svix-*`, `TeamTally-Signature`, `Stripe-Signature`) and content type to the API route (`users/webhooks/clerk`, `matches/webhooks/team-tally`, `payments/webhooks/stripe`) via service discovery
- does **not** forward browser credentials
- enforces a 1 MiB request size limit (413 when exceeded)
- returns the API's status code and body to the provider. The Team Tally and Stripe relays answer 502 or 504 when the API call fails or times out.
- uses an `HttpClient` with **`RemoveAllResilienceHandlers()`**, because the provider owns retries and a relay-level retry could duplicate or delay deliveries

The **API verifies signatures** on the raw body (Svix for Clerk, HMAC for Team Tally, the Stripe SDK for Stripe). The relay doesn't verify.

## Consequences

- The API stays private, and signature secrets are given only to the API.
- Any reformatting of the body in the relay would break signature verification, so relays must stay byte-for-byte pass-through.
- New webhook integrations follow the same pattern: a relay in the WebUI plus an anonymous, signature-verifying endpoint in the module, with tests for both (`*WebhookRelayTests` in WebUI.ComponentTests).
- Provider retries reach the API through the relay, so API webhook handling must be idempotent.
