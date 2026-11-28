# Foireann module

## Purpose / bounded context

A read-only proxy over the **Foireann** (GAA) Open Data API for competitions and fixtures/results. Responses are cached in the distributed cache (Redis). The module has no domain model and no database, and it takes no part in messaging.

## Projects

| Layer | Project |
|---|---|
| Domain | None |
| Application | [`SilverbridgeWeb.Modules.Foireann.Application`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Application) (queries, DTOs, `IFoireannService`) |
| Infrastructure | [`SilverbridgeWeb.Modules.Foireann.Infrastructure`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure) (composition root: [`FoireannModule.cs`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.Foireann.Presentation`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Presentation) |
| IntegrationEvents | None |

## Domain model

None. The DTOs that mirror the Foireann JSON are in [`Application/DTOs`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Application/DTOs): `FoireannPagedResponse<T>`, `FoireannCompetitionResponse` and `FoireannFixtureResponse`, plus their team, place, owner and division types.

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `foireann/competitions?activity&grade&season&format&additionalType&ownerId&search&page=0&size=20&sort` | None declared (see Gotchas) | `GetCompetitionsQuery` | `Foireann` |
| GET | `foireann/fixtures?isResult&startDateFrom&startDateTo&competitionId&activity&grade&search&page=0&size=20&sort` | None declared (see Gotchas) | `GetFixturesQuery` | `Foireann` |

Sources: [`GetCompetitions.cs`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Presentation/Competitions/GetCompetitions.cs) and [`GetFixtures.cs`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Presentation/Fixtures/GetFixtures.cs). There is no `Permissions.cs`.

## Commands & queries

| Type | Name | Notes |
|---|---|---|
| Query | `Competitions.GetCompetitionsQuery` | Maps to `Abstractions.GetCompetitionsQuery` and calls `IFoireannService.GetCompetitionsAsync` |
| Query | `Fixtures.GetFixturesQuery` | Maps to `Abstractions.GetFixturesQuery` and calls `IFoireannService.GetFixturesAsync` |

## Events published

None.

## Events consumed

None.

## Persistence

No database. [`CachedFoireannService`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/CachedFoireannService.cs) caches each response in `IDistributedCache` under the key `foireann:{competitions|fixtures}:{sha256(query JSON)}`, with an absolute TTL of `CacheTtlMinutes`.

## Configuration

Bound from the `Foireann` section to [`FoireannOptions`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannOptions.cs).

| Key | `modules.foireann.json` | `.Development.json` | Code default | Source |
|---|---|---|---|---|
| `Foireann:BaseUrl` | `https://api.foireann.ie/open-data/` | same | same | JSON |
| `Foireann:CacheTtlMinutes` | 60 | 15 | 15 | JSON |
| `Foireann:PrimaryApiKey` | None | None | `""` | AppHost env `Foireann__PrimaryApiKey`, from parameter `foireann-primary-api-key` (secret) |
| `Foireann:SecondaryApiKey` | None | None | `""` | AppHost env `Foireann__SecondaryApiKey`, from parameter `foireann-secondary-api-key` (secret) |

## External integrations

Foireann Open Data API. See [docs/integrations/foireann.md](../integrations/foireann.md).

- [`FoireannClient`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannClient.cs) is a typed `HttpClient` that calls `v1/competitions` and `v1/fixtures`. Query parameters are renamed for the API: `ownerId` becomes `owner.id`, `competitionId` becomes `competition.id`, and `activity`/`grade` become `competition.activity`/`competition.grade` for fixtures. A null response becomes an empty page.
- [`FoireannAuthDelegatingHandler`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannAuthDelegatingHandler.cs) sends `Authorization: Bearer <PrimaryApiKey>`. On **401** it retries once with `SecondaryApiKey`, if one is set, which allows key rotation.

## WebUI usage

[`FoireannApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/FoireannApiClient.cs) calls both endpoints.

## Tests

The module has **no test projects**. The global [`test/SilverbridgeWeb.ArchitectureTests`](../../test/SilverbridgeWeb.ArchitectureTests) has only `BookingsAndFoireannModules_ShouldNotDependOn_MatchesImplementation`.

## Gotchas

- The endpoints call neither `RequireAuthorization` nor `AllowAnonymous`, and the API configures no fallback authorization policy. In practice they are anonymous. This was inferred from the code and not tested.
- `sort` is passed through **without URL encoding**, because the upstream Spring API expects literal commas, e.g. `startDate,asc`. All other parameters are escaped.
- There are two different `GetCompetitionsQuery` and `GetFixturesQuery` records. The `Competitions`/`Fixtures` namespaces hold the CQRS `IQuery`. The `Abstractions` namespace holds the service argument, declared in `IFoireannService.cs`.
- Upstream exceptions are not converted to `Result` failures. HTTP errors from `GetFromJsonAsync` propagate.
