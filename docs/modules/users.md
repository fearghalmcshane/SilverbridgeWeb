# Users module

## Purpose / bounded context

Owns the club's user records, roles and permissions. Users are created and updated from **Clerk**, through a signed webhook and a startup backfill in the migrator. The permission set the API authorises against is resolved here: the claims transformation calls `IPermissionService`, which runs `GetUserPermissionsQuery`. Every other module learns about users from `UserRegisteredIntegrationEvent` and `UserProfileUpdatedIntegrationEvent`.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Users.Domain`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Domain) |
| Application | [`SilverbridgeWeb.Modules.Users.Application`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.Users.Infrastructure`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure) (composition root: [`UsersModule.cs`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/UsersModule.cs); [`PermissionService`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/Authorization/PermissionService.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Users.Presentation`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Users.IntegrationEvents`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`User`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Domain/Users/User.cs) | `Id`, `Email` (unique), `FirstName`, `LastName`, `IdentityId` (Clerk user id, unique), `Roles` | `Create` assigns the `Member` role. `AssignRole` does nothing if the role is already held. `RemoveRole` fails with `Users.RoleNotAssigned` if the user does not hold the role. `Update` raises an event only when a name actually changes. | `UserRegisteredDomainEvent`, `UserProfileUpdatedDomainEvent` |
| [`Role`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Domain/Users/Role.cs) | `Name` (PK) | Seeded: `Administrator`, `Booking Administrator`, `Communications Officer`, `Treasurer`, `Coach`, `Coaching Officer`, `Member` | None |
| [`Permission`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Domain/Users/Permission.cs) | `Code` (PK) | The seeded list of **every** permission code used by every module | None |

Role-to-permission seed data is in [`PermissionConfiguration.cs`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/Users/PermissionConfiguration.cs):

| Role | Permissions |
|---|---|
| Member | Profile, event search, ticket types, cart, orders, tickets, check-in |
| Communications Officer | `news:*` |
| Booking Administrator | `bookings:*` and `users:read` |
| Treasurer | `payments:*` |
| Coach | `coaching:read`, `coaching:write` |
| Coaching Officer | `coaching:*` and `users:coaches:manage` |
| Administrator | Everything |

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `users?search=&page=&pageSize=` | `users:roles:update` (every member holds `users:read`) | `GetUsersQuery` → a page of users with their roles | `Users` |
| GET | `users/profile` | `users:read` | `GetUserQuery(currentUser)` | `Users` |
| PUT | `users/profile` | `users:update` | `UpdateUserCommand(currentUser, …)` → 204 | `Users` |
| GET | `users/roles` | `users:read` | `GetUserRolesQuery(currentUser)` | `Users` |
| GET | `users/permissions` | `RequireAuthorization()` | None. Returns the caller's `permission` claims. | `Users` |
| POST | `users/{userId:guid}/roles` | `users:roles:update` | `AssignRoleCommand` → 204 | `Users` |
| DELETE | `users/{userId:guid}/roles/{roleName}` | `users:roles:update` | `RemoveRoleCommand` → 204 | `Users` |
| GET | `users/coaches?search=` | `users:coaches:manage` | `GetCoachesQuery` → the coaches, or with a search of 2 or more characters up to 20 matching users | `Users` |
| PUT | `users/coaches/{userId:guid}` | `users:coaches:manage` | `AssignRoleCommand`, always with the Coach role → 204 | `Users` |
| DELETE | `users/coaches/{userId:guid}` | `users:coaches:manage` | `RemoveRoleCommand`, always with the Coach role → 204 | `Users` |
| POST | `users/webhooks/clerk` | `AllowAnonymous`. Verified with a Svix signature. | `SyncUserFromClerkCommand` for `user.created` and `user.updated`. Other event types get 200 and are ignored. | `Users` |

Sources: [`Presentation/Users`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Presentation/Users). The Clerk webhook ([`ClerkWebhook.cs`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Presentation/Users/ClerkWebhook.cs)) accepts bodies up to 1 MiB and returns 401 when verification fails. Its public route is the WebUI relay `/webhooks/clerk` ([`ClerkWebhookRelay`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Webhooks/ClerkWebhookRelay.cs)).

## Commands & queries

- **Commands:**
  - `SyncUserFromClerkCommand` → user id. It creates the user, or for an existing `IdentityId` updates the names only.
  - `UpdateUserCommand`, `AssignRoleCommand`, `RemoveRoleCommand`.
- **Queries** (Dapper SQL on `users.*`):
  - `GetUserQuery`.
  - `GetUsersQuery`: searches name and email, and returns one page (1–100 users) with each user's roles.
  - `GetCoachesQuery`: for the Coaching Officer, who can't see the full user list or other roles.
  - `GetUserRolesQuery`: returns NotFound if the user has no roles.
  - `GetUserPermissionsQuery(IdentityId)`: returns the user id, display name and the distinct permission codes. It is used by the claims transformation.

## Events published

| Integration event | Raised from | Published by | Consumers |
|---|---|---|---|
| [`UserRegisteredIntegrationEvent`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.IntegrationEvents/UserRegisteredIntegrationEvent.cs) (`UserId`, `Email`, `FirstName`, `LastName`) | `UserRegisteredDomainEvent` | [`UserRegisteredDomainEventHandler`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Application/Users/SyncUserFromClerk/UserRegisteredDomainEventHandler.cs). It re-reads the user with `GetUserQuery`. | Ticketing, Attendance, Payments |
| [`UserProfileUpdatedIntegrationEvent`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.IntegrationEvents/UserProfileUpdatedIntegrationEvent.cs) (`UserId`, `FirstName`, `LastName`) | `UserProfileUpdatedDomainEvent` | [`UserProfileUpdatedDomainEventHandler`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Application/Users/UpdateUser/UserProfileUpdatedDomainEventHandler.cs) | Ticketing, Attendance, Payments |

## Events consumed

None. The inbox job is registered, but Presentation has no integration event handlers.

## Persistence

- Schema: `users` ([`Schemas.cs`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/Database/Schemas.cs)).
- DbContext: [`UsersDbContext`](../../src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/Database/UsersDbContext.cs).
- Tables: `users`, `roles`, `permissions`, `user_roles`, `role_permissions`, plus the outbox and inbox tables.
- Migrations:

  | Migration | Change |
  |---|---|
  | `20260107004714_CreateDatabase` | Initial schema |
  | `20260720214637_AddModifyRolesPermission` | Adds the role management permission |
  | `20260727222106_AddCommunicationsOfficerRoleAndNewsPermissions` | Adds the Communications Officer role and news permissions |
  | `20260809185256_AddBookingAdministratorRole` | Adds the Booking Administrator role |
  | `20260809194614_AddBookingApprovalPermission` | Adds a booking permission |
  | `20260809200114_AddBookingUpdatePermission` | Adds a booking permission |
  | `20260809205324_AddBookingDeletePermission` | Adds a booking permission |
  | `20261029161621_AddPaymentsPermissions` | Adds the payments permissions |
  | `20261229201249_AddCoachingRolesAndPermissions` | Adds the Coach and Coaching Officer roles and their permissions |

  New permissions and roles for **any** module are added by a Users migration.

## Configuration

| Key | `modules.users.json` | `.Development.json` | Source |
|---|---|---|---|
| `Users:Outbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 | JSON |
| `Users:Inbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 | JSON |
| `Clerk:WebhookSigningSecret` | None | None | AppHost env `Clerk__WebhookSigningSecret` on the API, from parameter `clerk-webhook-signing-secret` (secret). It is read on every request, and the request throws if the secret is missing. |
| `Clerk:Authority` | None | None | AppHost env `Clerk__Authority`, from parameter `clerk-authority`. Used for JWT validation in Common. |
| `Clerk:ApiKey`, `Clerk:BackfillOnStartup`, `Clerk:ApiBaseUrl` | None | None | **Migrator** only. `BackfillOnStartup` is `true` unless publishing. `ApiBaseUrl` defaults to `https://api.clerk.com/v1/`. |

## External integrations

Clerk. See [docs/integrations/clerk.md](../integrations/clerk.md).

- The webhook is verified with the Svix `Webhook.Verify` method against the raw body and headers.
- [`ClerkUserBackfillService`](../../src/Backend/SilverbridgeWeb.Migrator/ClerkUserBackfillService.cs), in the migrator, pages through the Clerk users API and sends `SyncUserFromClerkCommand` for each user.

## WebUI usage

[`UsersApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/UsersApiClient.cs) calls `GET users`, `GET users/profile`, `GET users/roles`, `GET users/permissions`, `POST users/{id}/roles` and `DELETE users/{id}/roles/{role}`.

`/admin/users` (`Pages/Admin/UserManagement.razor`) lists users, searches them by name or email, and changes their roles. `Member` is not offered there, because an account with no role cannot use the API. Administrators cannot remove their own `Administrator` role on the page; the API does not enforce this.

`/coaching/coaches` lets the Coaching Officer add and remove coaches. The role is fixed in the endpoint, so it can't be used to give any other role.

## Tests

| Project | Run |
|---|---|
| [`SilverbridgeWeb.Modules.Users.ArchitectureTests`](../../src/Backend/Modules/Users/test/SilverbridgeWeb.Modules.Users.ArchitectureTests) | `dotnet test --project src/Backend/Modules/Users/test/SilverbridgeWeb.Modules.Users.ArchitectureTests` |
| [`SilverbridgeWeb.Modules.Users.IntegrationTests`](../../src/Backend/Modules/Users/test/SilverbridgeWeb.Modules.Users.IntegrationTests) (Docker) | `dotnet test --project src/Backend/Modules/Users/test/SilverbridgeWeb.Modules.Users.IntegrationTests` |

The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) also checks that Users is isolated from other modules. There are no unit tests.

## Gotchas

- **Authorisation depends on this module.** [`CustomClaimsTransformation`](../../src/Backend/Common/SilverbridgeWeb.Common.Infrastructure/Authorization/CustomClaimsTransformation.cs) looks up the caller's Clerk identity id through `GetUserPermissionsQuery`. If the user is missing, or has no role with permissions, the query returns NotFound and the transformation **throws**.
  - A signed-in Clerk user must therefore be synced first, by the webhook or the backfill.
  - The transformation adds a second identity with `sub` (the internal user id), `display_name` and `permission` claims. `ClaimsPrincipal.GetUserId()` reads `sub`.
- **Adding a permission for another module** means three changes, all in this module: add it to `Permission`, seed it in `PermissionConfiguration` (role mapping included), and add a Users EF migration.
- `User.Create` uses `Guid.NewGuid()`, which breaks the ULID rule.
- A Clerk sync of an existing user updates the first and last name only. An email change in Clerk is **not** applied. `user.deleted` is ignored.
- The webhook catches every exception from verification (`catch { }`) and returns 401.
