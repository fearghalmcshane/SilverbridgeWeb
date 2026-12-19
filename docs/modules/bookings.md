# Bookings module

## Purpose / bounded context

Booking of club facilities such as pitches, the hall and the bowls room. Authorised users request one-off or weekly-recurring bookings. Booking administrators approve, edit and delete them. The database prevents overlapping bookings for the same facility. The module does not take part in cross-module messaging.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.Bookings.Domain`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Domain) |
| Application | [`SilverbridgeWeb.Modules.Bookings.Application`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.Bookings.Infrastructure`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Infrastructure) (composition root: [`BookingsModule.cs`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Infrastructure/BookingsModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Bookings.Presentation`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.Bookings.IntegrationEvents`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.IntegrationEvents). This project is empty and contains only the `.csproj`. |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`Facility`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Domain/Facilities/Facility.cs) | `Id` (ULID), `Name` (unique), `Description`, `Color` (`#RRGGBB`) | `Create` only | None |
| [`Booking`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Domain/Bookings/Booking.cs) | `Id` (ULID), `FacilityId`, `Title`, `BookerName`, `ContactName`, `StartsAtUtc`, `EndsAtUtc`, `IsPublic`, `Status` | The end must be after the start. A new booking is `Pending`. `Approve()` works only from `Pending` (otherwise `Bookings.NotPending`). `Cancel()` fails if the booking is already `Cancelled`. `Update()` cannot change `BookerName`. | None |

[`BookingStatus`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Domain/Bookings/BookingStatus.cs): `Pending`, `Confirmed`, `Cancelled`. The value is stored as a string.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `bookings?fromUtc=&toUtc=` | `bookings:read` | `GetBookingsQuery` | `Bookings` |
| POST | `bookings` | `bookings:create` | `CreateBookingCommand` → id of the first occurrence | `Bookings` |
| PUT | `bookings/{id:guid}` | `bookings:update` | `UpdateBookingCommand` → 204 | `Bookings` |
| PUT | `bookings/{id:guid}/approve` | `bookings:approve` | `ApproveBookingCommand` → 204 | `Bookings` |
| DELETE | `bookings/{id:guid}` | `bookings:delete` | `DeleteBookingCommand` (soft cancel) → 204 | `Bookings` |
| GET | `bookings/facilities` | `bookings:read` | `GetFacilitiesQuery` | `Bookings` |
| POST | `bookings/facilities` | `bookings:facilities:create` | `AddFacilityCommand` | `Bookings` |

Sources: [`Presentation/Bookings`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Presentation/Bookings) and [`Presentation/Facilities`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Presentation/Facilities). The permission constants are `public` in [`Permissions.cs`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Presentation/Permissions.cs). In the other modules they are `internal`.

## Commands & queries

| Type | Name | Notes |
|---|---|---|
| Command | `CreateBookingCommand` | `BookerName` comes from the caller's `display_name` claim. [`BookingRecurrence`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Application/Bookings/CreateBooking/BookingRecurrence.cs) expands weekly recurrence in **Europe/Dublin** time, up to 365 days ahead. All occurrences are inserted together, or none are. |
| Command | `UpdateBookingCommand` | Checks for overlap and excludes the booking itself |
| Command | `ApproveBookingCommand` | `Pending` → `Confirmed` |
| Command | `DeleteBookingCommand` | Sets `Status = Cancelled`. The row is not deleted. |
| Command | `AddFacilityCommand` | Unique name, enforced both before saving and by the DB unique index |
| Query | `GetBookingsQuery(FromUtc, ToUtc, IncludePrivateDetails)` | The range must be valid and no longer than 366 days. Cancelled bookings are excluded. |
| Query | `GetFacilitiesQuery` | Ordered by name |

## Events published

None. The IntegrationEvents project is empty.

## Events consumed

None.

## Persistence

- Schema: `bookings` ([`Schemas.cs`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Infrastructure/Database/Schemas.cs)).
- DbContext: [`BookingsDbContext`](../../src/Backend/Modules/Bookings/SilverbridgeWeb.Modules.Bookings.Infrastructure/Database/BookingsDbContext.cs).
- Tables: `facilities`, `bookings`, plus the outbox and inbox tables. The model maps them, but no outbox or inbox job is registered.
- Seeded facilities (via `HasData`): Top Field, Big Field, Wee Field, Hall, Bowls Room.
- Notable migrations:
  - `20260714000000_CreateBookingsSchema`
  - `20260714144840_CreateDatabase`
  - `20260809190116_SeedBookingFacilities`. Besides the seed data, this adds the `btree_gist` extension and the exclusion constraint `ex_bookings_facility_time`: `EXCLUDE USING gist (facility_id WITH =, tstzrange(starts_at_utc, ends_at_utc, '[)') WITH &&) WHERE (status <> 'Cancelled')`.
  - `20260809194609_AddBookingContactName`

## Configuration

`modules.bookings.json` and `modules.bookings.Development.json` are both `{ "Bookings": {} }`. No keys are read, and the AppHost injects no module-specific environment variables.

## External integrations

None.

## WebUI usage

[`BookingsApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/BookingsApiClient.cs) calls every endpoint above. On [`FacilityBookings.razor`](../../src/Frontend/SilverbridgeWeb.WebUI/Pages/FacilityBookings.razor), the week view is a facility-by-day grid (a day-by-day agenda on phones), pending requests for the next 365 days are listed whatever dates are shown, and the form warns about clashes before saving. [`BookingSchedule`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Bookings/BookingSchedule.cs) repeats the `BookingRecurrence` rules for that warning, so change both together. The API still decides. The WebUI mirrors the permission strings in [`AppPermissions.cs`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Authorization/AppPermissions.cs).

## Tests

The module has **no test projects**: no architecture, unit or integration tests. The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) has only `BookingsAndFoireannModules_ShouldNotDependOn_MatchesImplementation`. There is no general isolation test for Bookings.

## Gotchas

- **Overlaps are enforced in two places.** The handlers check for overlaps first, and the PostgreSQL exclusion constraint catches races. `BookingRepository.TryInsert*/TryUpdateAsync` turn `ExclusionViolation` into `Bookings.FacilityUnavailable` (409).
- `GetBookings` redacts private bookings to the title "Private Booking" and empty names, unless the caller has `bookings:approve` or `bookings:update`.
- Recurrence uses Europe/Dublin wall-clock time, so the UTC times of occurrences move across daylight-saving changes.
- `CreateBookingCommandHandler` and `UpdateBookingCommandHandler` do not call `IUnitOfWork`. The repository's `TryInsertRangeAsync`/`TryUpdateAsync` save the changes.
- Some commands have no validator: `ApproveBookingCommand`, `DeleteBookingCommand`, `GetBookingsQuery`.
