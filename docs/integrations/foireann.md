# Foireann

[Foireann](https://www.foireann.ie) is the GAA's national membership and competition platform. The site reads **competitions** and **fixtures/results** from Foireann's open-data API through the **Foireann** module, which is a pure integration: it has no Domain project, database, outbox or inbox.

Code: [src/Backend/Modules/Foireann](../../src/Backend/Modules/Foireann). Module reference: [docs/modules/foireann.md](../modules/foireann.md).

## Flow

```
WebUI Fixtures.razor / Competitions.razor
  → FoireannApiClient (no auth handler)
  → API GET foireann/fixtures | foireann/competitions   (anonymous)
  → GetFixturesQuery / GetCompetitionsQuery (Application)
  → IFoireannService = CachedFoireannService (IDistributedCache, Redis)
  → FoireannClient (typed HttpClient) + FoireannAuthDelegatingHandler
  → https://api.foireann.ie/open-data/v1/fixtures | v1/competitions
```

| API endpoint | Query parameters (all optional) |
|---|---|
| `GET foireann/fixtures` | `isResult`, `startDateFrom`, `startDateTo`, `competitionId`, `activity`, `grade`, `search`, `page` (default 0), `size` (default 20), `sort` |
| `GET foireann/competitions` | `activity`, `grade`, `season`, `format`, `additionalType`, `ownerId`, `search`, `page` (default 0), `size` (default 20), `sort` |

[`FoireannClient`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannClient.cs) maps these to Foireann's query names (for example `competition.id`, `competition.activity`, `owner.id`).

## Authentication

[`FoireannAuthDelegatingHandler`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/FoireannAuthDelegatingHandler.cs) sends `Authorization: Bearer <PrimaryApiKey>`. If Foireann answers **401** and a secondary key is configured, it retries once with `SecondaryApiKey`, so keys can be rotated without downtime.

## Caching

[`CachedFoireannService`](../../src/Backend/Modules/Foireann/SilverbridgeWeb.Modules.Foireann.Infrastructure/CachedFoireannService.cs) caches each response in `IDistributedCache` (Redis, or in-memory if Redis is unreachable at startup) under `foireann:<competitions|fixtures>:<hash of query>`. The absolute expiry is `Foireann:CacheTtlMinutes`.

## Configuration

`FoireannOptions`, section `Foireann`:

| Key | Where | Value |
|---|---|---|
| `BaseUrl` | `modules.foireann.json` | `https://api.foireann.ie/open-data/` |
| `CacheTtlMinutes` | `modules.foireann.json` / `.Development.json` | 60 in production, 15 in Development |
| `PrimaryApiKey` | AppHost parameter `foireann-primary-api-key` → `Foireann__PrimaryApiKey` | secret |
| `SecondaryApiKey` | AppHost parameter `foireann-secondary-api-key` → `Foireann__SecondaryApiKey` | secret |

`AddModuleConfiguration` re-adds environment variables after the module JSON files, so the injected keys take precedence over JSON placeholders.

## Tests

The Foireann module has no dedicated test project. The global architecture test `BookingsAndFoireannModules_ShouldNotDependOn_MatchesImplementation` covers its dependencies.
