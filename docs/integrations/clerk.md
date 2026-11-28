# Clerk (authentication and users)

[Clerk](https://clerk.com) is the identity provider. Clerk owns sign-in and credentials. The **Users** module keeps a local copy of each user (`users.users`, keyed by the Clerk user id in `identity_id`) together with roles and permissions, which drive authorization.

## Where Clerk is used

| Component | How | Code |
|---|---|---|
| WebUI | OpenID Connect (authorization code flow, scopes `openid profile email`, `SaveTokens = true`) with a cookie session. Scheme name `Clerk`. Routes `/authentication/login` (challenge) and `/authentication/logout`. | [WebUI Program.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Program.cs) |
| WebUI → API | `AuthorizationHandler` reads the saved `access_token` for the `Clerk` scheme and sends it as `Authorization: Bearer`. | [AuthorizationHandler.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Authentication/AuthorizationHandler.cs) |
| API | JWT bearer with `Authority = Clerk:Authority`. Audience validation is off because Clerk tokens have no audience by default. | [AuthenticationExtensions.cs](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Authentication/AuthenticationExtensions.cs) |
| API | `CustomClaimsTransformation` looks up the user's permissions by Clerk user id (`IPermissionService` → `GetUserPermissionsQuery`) and adds `sub`, `display_name` and `permission` claims. If the user isn't in the Users schema yet, the query returns `UserErrors.NotFound`, and the transformation throws. | [Authorization/](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Authorization) |
| API | `POST users/webhooks/clerk` syncs users from Clerk webhooks. | [ClerkWebhook.cs](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Presentation/Users/ClerkWebhook.cs) |
| Migrator | Optional backfill of all Clerk users on startup. | [ClerkUserBackfillService.cs](../../src/Backend/SilverbridgeWeb.Migrator/ClerkUserBackfillService.cs) |

## User webhooks

1. Clerk (via Svix) posts to the public WebUI at `/webhooks/clerk`.
2. [ClerkWebhookRelay](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/ClerkWebhookRelay.cs) streams the body and forwards `Content-Type`, `svix-id`, `svix-timestamp` and `svix-signature` to the API at `users/webhooks/clerk`. It returns the API's status code and body unchanged. The relay has a 1 MiB request limit and no retries (`RemoveAllResilienceHandlers`), because Clerk owns retries.
3. The API reads the raw body and verifies it with the Svix library using `Clerk:WebhookSigningSecret`. A failed verification returns **401**. The endpoint also has a 1 MiB request limit.
4. `user.created` and `user.updated` send `SyncUserFromClerkCommand(clerkUserId, primaryEmail, firstName, lastName)`. Other event types return 200 and are ignored.
5. The sync creates the user with the **Member** role and raises `UserRegisteredDomainEvent`, or updates the existing user's name, which raises `UserProfileUpdatedDomainEvent`. These become `UserRegisteredIntegrationEvent` / `UserProfileUpdatedIntegrationEvent`, consumed by Attendance, Ticketing and Payments (see [messaging.md](../architecture/messaging.md#cross-module-event-map)).

Roles beyond Member are assigned in the app (Users endpoints `AssignUserRole` / `RemoveUserRole`, permission `users:roles:update`), not in Clerk.

## Backfill

The migrator runs `ClerkUserBackfillService` after migrations when `Clerk:BackfillOnStartup` is true. The AppHost sets it to `true` in run mode and `false` in publish mode. The service pages through `GET users` on the Clerk Backend API (`Clerk:ApiBaseUrl`, default `https://api.clerk.com/v1/`, page size 100) with `Clerk:ApiKey`. It skips users without a primary email, defaults missing names to "Unknown" / "User", and sends the same `SyncUserFromClerkCommand`.

## Parameters

Set these locally as AppHost user secrets (`Parameters:<name>`). In production, the deploy workflow supplies them from `ASPIRE_*` GitHub secrets.

| Parameter | Injected as | Used by |
|---|---|---|
| `clerk-authority` | `Clerk__Authority` | API, WebUI, migrator |
| `clerk-client-id` | `Clerk__ClientId` | WebUI |
| `clerk-client-secret` (secret) | `Clerk__ClientSecret` | WebUI |
| `clerk-webhook-signing-secret` (secret) | `Clerk__WebhookSigningSecret` | API |
| `clerk-api-key` (secret) | `Clerk__ApiKey` | Migrator (backfill) |

## Clerk dashboard setup

- Create an OAuth/OIDC application for the WebUI and use its client id and secret. The redirect URI is the WebUI's `/signin-oidc`, which is the ASP.NET Core OpenID Connect default callback path; the app doesn't override it.
- Create a webhook endpoint for `https://<site>/webhooks/clerk` subscribed to `user.created` and `user.updated`, and store its signing secret as `clerk-webhook-signing-secret`.

## Tests

```powershell
dotnet test --project src\Frontend\test\SilverbridgeWeb.WebUI.ComponentTests --filter-class "*ClerkWebhookRelayTests"
```
