---
name: add-webhook-integration
description: Adds an inbound webhook from an external provider end to end — public WebUI relay endpoint that forwards the raw body and signature headers to the private API without retries, API endpoint in the owning module that verifies the HMAC signature with a secret supplied as an Aspire parameter, ping/handshake handling, idempotent persistence keyed on the provider's event id, an outbox domain event, and tests. Modelled on Team Tally (Matches), Stripe (Payments) and Clerk (Users). Use when asked to "receive webhooks from X", "add a webhook endpoint", "integrate provider callbacks", "handle X events", "verify webhook signatures", or "relay a webhook to the API".
---

# Add a webhook integration

Only `silverbridgeweb-webui` is public, so every webhook has two hops:

```
Provider ──POST /webhooks/<provider>──▶ WebUI relay (Services/Webhooks/<Provider>WebhookRelay.cs)
         ──POST <module>/webhooks/<provider>──▶ API endpoint (owning module's Presentation)
                                                 verify signature → parse → idempotent store → outbox event
```

The relay never retries (the provider owns retries) and passes the API's status code straight back, so the provider
sees 401/400/5xx and retries only what wasn't stored.

Reference implementations — copy the closest one:

| Piece | Team Tally (best template) | Stripe | Clerk |
|---|---|---|---|
| WebUI relay | `src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/TeamTallyWebhookRelay.cs` | `.../Webhooks/StripeWebhookRelay.cs` | `.../Webhooks/ClerkWebhookRelay.cs` (mapped inline in `Program.cs`) |
| API endpoint | `src/Backend/Modules/Matches/SilverbridgeWeb.Modules.Matches.Presentation/TeamTallyWebhook.cs` | `src/Backend/Modules/Payments/SilverbridgeWeb.Modules.Payments.Presentation/Webhooks/StripeWebhook.cs` | `src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Presentation/Users/ClerkWebhook.cs` |
| Signature check | `Matches.Presentation/TeamTallySignatureVerifier.cs` (hand-written HMAC-SHA256) | `Payments.Infrastructure/StripeIntegration/StripeWebhookVerifier.cs` (Stripe SDK) | Svix `Webhook.Verify` |
| Options | `Matches.Presentation/TeamTallyWebhookOptions.cs`, bound in `MatchesModule.cs` | `PaymentsOptions` in `PaymentsModule.cs` | `configuration["Clerk:WebhookSigningSecret"]` |
| Idempotent store | `Matches.Infrastructure/Matches/MatchCompletionRepository.cs` (unique indexes) | `Payments.Infrastructure/Webhooks/ProviderWebhookInbox.cs` (`ON CONFLICT (id) DO NOTHING`, processed later by `ProcessProviderWebhooksJob`) | — |
| Tests | `Matches.UnitTests/TeamTallySignatureVerifierTests.cs`, `Matches.UnitTests/TeamTallyWebhookPayloadParserTests.cs`, `Matches.IntegrationTests/TeamTallyWebhookPostgreSqlTests.cs`, `WebUI.ComponentTests/TeamTallyWebhookRelayTests.cs` | `Payments.UnitTests/StripeWebhookTests.cs`, `WebUI.ComponentTests/StripeWebhookRelayTests.cs` | `WebUI.ComponentTests/ClerkWebhookRelayTests.cs` |

## Steps

1. **Secret as an Aspire parameter** (`src/Aspire/SilverbridgeWeb.AppHost/Program.cs`), injected only into the API:

   ```csharp
   IResourceBuilder<ParameterResource> acmeWebhookSigningSecret = builder.AddParameter("acme-webhook-signing-secret", secret: true);
   // on the api resource:
       .WithEnvironment("Acme__WebhookSigningSecret", acmeWebhookSigningSecret)
   ```

   Locally: `dotnet user-secrets set "Parameters:acme-webhook-signing-secret" "<secret>" --project src/Aspire/SilverbridgeWeb.AppHost`.
   Deployed sites need it in both workflows, or the Dokploy deploy fails:
   - `.github/workflows/deploy-dokploy.yml` (dev now, production after the cutover): add
     `ACME_WEBHOOK_SIGNING_SECRET: ${{ secrets.ASPIRE_ACME_WEBHOOK_SIGNING_SECRET }}` to the "Write the .env file" step's `env:`, and add
     the name to its list of required names.
   - `.github/workflows/deploy-production.yml` (Azure, until the cutover): add
     `Parameters__acme-webhook-signing-secret: ${{ secrets.ASPIRE_ACME_WEBHOOK_SIGNING_SECRET }}`.

   Tell the user to create the GitHub secret for each environment before merging. Never put the secret in `modules.*.json`.

2. **Options with fail-fast validation** in the owning module (`TeamTallyWebhookOptions` + `MatchesModule.AddMatchesModule`):

   ```csharp
   services.AddOptions<AcmeWebhookOptions>()
       .Bind(configuration.GetSection("Acme"))
       .Validate(options => !string.IsNullOrWhiteSpace(options.WebhookSigningSecret), "Acme:WebhookSigningSecret is required.")
       .ValidateOnStart();
   ```

3. **Signature verifier** — prefer the provider's SDK (Stripe `EventUtility.ValidateSignature`, Svix). Otherwise copy
   `TeamTallySignatureVerifier`: HMAC-SHA256 over the **raw bytes** (`"{timestamp}.{body}"`), a ±5 minute timestamp
   tolerance against `IDateTimeProvider.UtcNow`, multiple `v1=` signatures accepted (secret rotation), and
   `CryptographicOperations.FixedTimeEquals` for comparison. Make it a `public static` class (or an injected service
   behind an Application interface like `IProviderWebhookVerifier`) so it's unit-testable.

4. **API endpoint** — `internal sealed class AcmeWebhook : IEndpoint` in the owning module's Presentation, route
   `<module>/webhooks/<provider>` (e.g. `matches/webhooks/team-tally`, `payments/webhooks/stripe`). Follow `TeamTallyWebhook.cs`:
   - Read the body with a bounded reader (`MaxRequestBodySize = 1024 * 1024`; return 413 when exceeded) and add
     `.WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodySize))`.
   - Take the signature header only if it occurs exactly once; verify **before** parsing; return `Results.Unauthorized()`
     and log the rejection reason (never the secret or full payload).
   - Decode with strict UTF-8 (`new UTF8Encoding(false, true)`) and parse defensively; malformed → `Results.BadRequest()`.
   - Handshake/test events (Team Tally `ping`) → `Results.Ok()` without storing anything. Unsupported event types → log + `Results.Ok()` so the provider stops retrying.
   - Supported events → `sender.Send(new CaptureAcmeEventCommand(..., originalJson))`; return `Results.Ok()` both for "captured"
     and "already captured"; map genuine conflicts with `ApiResults.Problem(result)`.
   - `.AllowAnonymous()` (the signature is the authentication) and `.WithTags(...)`.

5. **Idempotent persistence + outbox.** Providers deliver at least once and may send concurrently:
   - Key on the provider's ids with unique indexes (Matches: `ux_match_completions_provider_event_id`,
     `ux_match_completions_provider_match_id`) and keep the first valid event. On `DbUpdateException` with a
     `PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }` for those constraints, clear the change tracker and
     re-read to return `AlreadyCaptured` (see `MatchCompletionRepository.CaptureAsync`). Or store raw events with
     `INSERT ... ON CONFLICT (id) DO NOTHING` and process them in a Quartz job (Payments).
   - Store the original JSON for audit/reprocessing.
   - Raise a domain event from the aggregate's factory (`MatchCompletion.Create` → `MatchCompletedDomainEvent`) so other
     modules react through the outbox (see the `add-integration-event` skill), never synchronously inside the webhook.
   - Add the tables/indexes with the `add-ef-migration` skill.

6. **WebUI relay** — copy `TeamTallyWebhookRelay.cs` to `Services/Webhooks/AcmeWebhookRelay.cs` and change `PublicPath`
   (`/webhooks/acme`), the backend path, and `SignatureHeader` (forward **only** the provider's signature headers — never
   cookies or `Authorization`). Keep the byte-for-byte body copy, `Content-Type` passthrough, the 413 size guard and the
   502/504 mapping. Register it in `src/Frontend/SilverbridgeWeb.WebUI/Program.cs` without resilience handlers and map it:

   ```csharp
   #pragma warning disable EXTEXP0001 // Acme owns delivery retries.
   builder.Services.AddHttpClient<AcmeWebhookRelay>(client =>
   {
       client.BaseAddress = new("https+http://silverbridgeweb-api/");
   })
   .RemoveAllResilienceHandlers();
   #pragma warning restore EXTEXP0001

   // after app.MapDefaultEndpoints() with the other relays:
   AcmeWebhookRelay.MapEndpoint(app);
   ```

   `MapEndpoint` sets `.AllowAnonymous().DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodySize))`.

7. **Tests**
   - Unit (module UnitTests): verifier accepts a correct signature, rejects tampered body / stale timestamp / missing or malformed
     header / wrong secret; parser handles ping, supported and unsupported types, and invalid shapes.
   - Relay (`src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests/AcmeWebhookRelayTests.cs`, copy `TeamTallyWebhookRelayTests`):
     exact body and only the signature header forwarded, backend status/body/content-type returned, oversized body rejected before forwarding.
   - Integration (module IntegrationTests, Docker): host the module + relay like `TeamTallyWebhookPostgreSqlTests` and assert a
     signed event is stored once with one outbox message, duplicates are acknowledged, unsigned requests get 401, ping stores nothing.

8. **Docs**: provider setup (URL `https://<site>/webhooks/acme`, events, secret name) in `docs/integrations/<provider>.md`,
   the endpoint in `docs/modules/<module>.md`, and the parameter in the `aspire` skill's parameter table if it's a new one.

## Verify

```bash
dotnet build
dotnet test --project src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.UnitTests
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests --filter-class "*AcmeWebhookRelayTests"
docker info && dotnet test --project src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.IntegrationTests
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
```

Then `aspire start`, send a signed sample to the WebUI `/webhooks/acme` URL from `aspire describe` (or use the provider's
"send test event"), and check `aspire logs silverbridgeweb-api` plus the module's tables / `outbox_messages` in pgAdmin.

## Common mistakes

- Leaving the default resilience handler on the relay client — it retries POSTs, duplicating deliveries and fighting the provider's retry schedule.
- Re-serialising or re-encoding the body (e.g. `ReadAsStringAsync` + `StringContent`) before verifying — signatures are over the exact bytes.
- Verifying after parsing, or comparing signatures with `==` instead of `FixedTimeEquals`.
- Returning 4xx for unsupported event types or duplicates — the provider keeps retrying; acknowledge with 200.
- Returning 200 when storage failed — the event is lost; let it fail so the provider retries.
- Doing slow/cross-module work inside the request instead of raising a domain event for the outbox.
- Forgetting `.AllowAnonymous()` on the API endpoint / relay — there's no fallback policy today, but every existing
  webhook declares it explicitly so a future fallback policy can't silently reject deliveries.
- Forwarding `Authorization`/cookies through the relay, or exposing the API endpoint publicly instead of via the WebUI.
- Putting the signing secret in config files or logs.
