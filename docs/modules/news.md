# News module

## Purpose / bounded context

Club news articles and news categories, with image and video media stored in Azure Blob Storage. Articles move from `Draft` to `Published` to `Archived`. An article can be a **match report**, which adds structured score details. When Matches publishes a completed Team Tally match, News creates a *draft* match report automatically, at most once per match.

## Projects

| Layer | Project |
|---|---|
| Domain | [`SilverbridgeWeb.Modules.News.Domain`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain) |
| Application | [`SilverbridgeWeb.Modules.News.Application`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application) |
| Infrastructure | [`SilverbridgeWeb.Modules.News.Infrastructure`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure) (composition root: [`NewsModule.cs`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/NewsModule.cs)) |
| Presentation | [`SilverbridgeWeb.Modules.News.Presentation`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation) |
| IntegrationEvents | [`SilverbridgeWeb.Modules.News.IntegrationEvents`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.IntegrationEvents) |

## Domain model

| Entity | Key fields | Invariants / behaviour | Domain events raised |
|---|---|---|---|
| [`Article`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Articles/Article.cs) (aggregate) | `Id` (ULID), `CategoryId`, `AuthorUserId/FirstName/LastName`, `Title`, `Slug` (unique), `Summary`, `Content`, `ArticleType`, `Status`, `PublishedAtUtc?`, `CreatedAtUtc`, `UpdatedAtUtc?`, `Media`, `MatchReportDetails?` | Starts as `Draft`. `Publish` fails if the article is already published or archived. `Archive` fails if it is already archived. `LinkMatchReportSource` requires match report details. | `ArticleCreatedDomainEvent`, `ArticleUpdatedDomainEvent`, `ArticlePublishedDomainEvent`, `ArticleArchivedDomainEvent`, `ArticleMediaAddedDomainEvent` |
| [`ArticleMedia`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Articles/ArticleMedia.cs) | `Id` (ULID), `ArticleId`, `BlobUrl`, `MediaType` (`image` or `video`), `AltText?`, `DisplayOrder` | Created through `Article.AddMedia` | None |
| [`MatchReportDetails`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Articles/MatchReportDetails.cs) | PK = `ArticleId`, home and away team, goals and points, `Competition?`, `Venue?`, `MatchDateUtc?`, `SourceProvider?`, `SourceMatchId?` | Dates are forced to `DateTimeKind.Utc` | None |
| [`Category`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Categories/Category.cs) | `Id` (ULID), `Name`, `IsArchived` | None | `CategoryCreatedDomainEvent`, `CategoryNameChangedDomainEvent`, `CategoryArchivedDomainEvent` |

Enums and constants:

| Name | Values |
|---|---|
| `ArticleStatus` | `Draft=0`, `Published=1`, `Archived=2` |
| `ArticleType` | `Standard=0`, `MatchReport=1` |
| [`WellKnownCategories.MatchReportsId`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Categories/WellKnownCategories.cs) | `83eafc8f-b4b6-4f4f-8f7c-4f7e15371641` |
| [`SystemAuthors.TeamTally`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Articles/SystemAuthors.cs) | Fixed GUID author "Team Tally" |
| [`MatchReportSources.TeamTally`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Domain/Articles/MatchReportSources.cs) | `"TeamTally"` |

## Endpoints

| Method | Route | Auth | Dispatches | Tag |
|---|---|---|---|---|
| GET | `news/articles?categoryId&page=1&pageSize=15` | **AllowAnonymous** | `GetArticlesQuery` (published only) | `News` |
| GET | `news/articles/{slug}` | **AllowAnonymous** | `GetArticleQuery(null, slug)` (published only) | `News` |
| GET | `news/articles/id/{id}` | `news:read` | `GetArticleQuery(id, null)` (any status) | `News` |
| GET | `news/admin/articles?categoryId&status&includeAllStatuses=true&page&pageSize` | `news:search` | `GetArticlesQuery` | `News` |
| POST | `news/articles` | `news:create` | `CreateArticleCommand` | `News` |
| PUT | `news/articles/{id}` | `news:update` | `UpdateArticleCommand` → 204 | `News` |
| PUT | `news/articles/{id}/publish` | `news:publish` | `PublishArticleCommand` → 204 | `News` |
| PUT | `news/articles/{id}/archive` | `news:delete` | `ArchiveArticleCommand` → 204 | `News` |
| POST | `news/articles/{id}/media` (multipart: `file`, `altText`, `displayOrder`) | `news:media:upload`, `DisableAntiforgery` | uploads the blob, then `AddArticleMediaCommand` | `News` |
| GET | `news/categories` | **AllowAnonymous** | `GetCategoriesQuery` | `News` |
| POST | `news/categories` | `news:categories:update` | `CreateCategoryCommand` | `News` |

Sources: [`Presentation/Articles`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Articles) and [`Presentation/Categories`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Categories).

[`UploadArticleMedia`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Articles/UploadArticleMedia.cs) checks the upload before storing it:

- The file must be 25 MB or smaller.
- The extension and content type must be one of `.jpg/.jpeg/.png/.gif/.webp/.mp4/.webm/.mov`.
- The file's magic bytes must match its extension ([`FileSignatureValidator`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Articles/FileSignatureValidator.cs)).
- If the command fails, the uploaded blob is deleted.

## Commands & queries

- **Commands:**
  - `CreateArticleCommand` and `UpdateArticleCommand`: the slug must match `^[a-z0-9]+(?:-[a-z0-9]+)*$` and be unique, and match report fields are required when `ArticleType == MatchReport`.
  - `PublishArticleCommand`, `ArchiveArticleCommand`, `AddArticleMediaCommand`, `CreateCategoryCommand`.
  - [`CreateMatchReportFromCompletionCommand`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application/Articles/CreateMatchReportFromCompletion/CreateMatchReportFromCompletionCommandHandler.cs) → `Guid?`. It returns `null` if a report already exists for the source match.
- **Queries** (Dapper): `GetArticlesQuery` (page ≤ 0 becomes 1, page size ≤ 0 becomes 15, maximum 100; the featured image is the media item with the lowest `display_order`), `GetArticleQuery` (by id or slug), `GetCategoriesQuery`.

## Events published

| Integration event | Raised from | Published by | Consumers |
|---|---|---|---|
| [`ArticlePublishedIntegrationEvent`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.IntegrationEvents/ArticlePublishedIntegrationEvent.cs) (`ArticleId`, `Title`, `Summary`, `Slug`, `CategoryId`, `PublishedAtUtc`) | `ArticlePublishedDomainEvent` | [`ArticlePublishedDomainEventHandler`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application/Articles/PublishArticle/ArticlePublishedDomainEventHandler.cs) | **None yet** |

## Events consumed

| Integration event | Publisher | Handler | Dispatches |
|---|---|---|---|
| `MatchCompletedIntegrationEvent` | Matches | [`MatchCompletedIntegrationEventHandler`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Matches/MatchCompletedIntegrationEventHandler.cs) | `CreateMatchReportFromCompletionCommand` (source `TeamTally`, `ProviderMatchId`) |

## Persistence

- Schema: `news` ([`Schemas.cs`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/Database/Schemas.cs)). This `Schemas` class is `public`; in the other modules it is `internal`.
- DbContext: [`NewsDbContext`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/Database/NewsDbContext.cs). A design-time [`NewsDbContextFactory`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/Database/NewsDbContextFactory.cs) is used by `dotnet ef`.
- Tables: `articles`, `categories`, `article_media`, `match_report_details`, plus the outbox and inbox tables.
- Seeded categories: Club News, Community, Match Reports, Fundraising.
- Indexes:
  - `articles.slug` is unique.
  - `match_report_details (source_provider, source_match_id)` is unique, filtered on `source_match_id IS NOT NULL`.
- Migrations:
  - `20260727223003_CreateDatabase`
  - `20260727231216_AddArticleAuthorName`
  - `20260803211311_AddArticleTypeAndMatchReportDetails`
  - `20261012232623_AddMatchReportSource`

## Configuration

| Key | `modules.news.json` | `.Development.json` |
|---|---|---|
| `News:Outbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |
| `News:Inbox:IntervalInSeconds` / `BatchSize` | 5 / 50 | 15 / 20 |

The blob container client `newsMedia` (container `news-media`) is registered in the API's `Program.cs`, as described in [blob storage](../integrations/blob-storage.md). Its connection comes from the AppHost reference `WithReference(newsMedia)`: Azurite locally, Azure Storage when deployed.

## External integrations

Azure Blob Storage. See [docs/integrations/blob-storage.md](../integrations/blob-storage.md).

- [`AzureBlobFileStorageService`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/FileStorage/AzureBlobFileStorageService.cs) names blobs `{ulid}{ext}` and returns the blob URI.
- [`NewsMediaContainerInitializer`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/FileStorage/NewsMediaContainerInitializer.cs) is a background service. It ensures the container exists with **Blob**-level public read access, and only logs a warning if that fails.

Match reports come from Team Tally indirectly, through Matches. See [docs/integrations/team-tally.md](../integrations/team-tally.md).

## WebUI usage

[`NewsApiClient`](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/NewsApiClient.cs) calls every endpoint above.

## Tests

| Project | Kind | Run |
|---|---|---|
| [`SilverbridgeWeb.Modules.News.ArchitectureTests`](../../src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.ArchitectureTests) | Layer rules | `dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.ArchitectureTests` |
| [`SilverbridgeWeb.Modules.News.UnitTests`](../../src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests) | Match report handler, validator, `MatchReportDraftComposer` | `dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests` |
| [`SilverbridgeWeb.Modules.News.IntegrationTests`](../../src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.IntegrationTests) | `MatchCompletedInboxPostgreSqlTests` (Testcontainers, **Docker required**) | `dotnet test --project src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.IntegrationTests` |

## Gotchas

- **Match report idempotency.** The handler checks `MatchReportExistsForSourceAsync`, and the filtered unique index backs that check up. A redelivered `MatchCompletedIntegrationEvent` therefore never creates a second report.
- Generated drafts come from [`MatchReportDraftComposer`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application/Articles/CreateMatchReportFromCompletion/MatchReportDraftComposer.cs):
  - Dates are converted from UTC to **Europe/Dublin** for the text and the slug.
  - The club side is treated as home unless `VenueType == "away"`.
  - The slug is `{team}-v-{opponent}-{yyyy-MM-dd}`. On a collision it gets a `-N` suffix, up to 50 attempts.
- EF Core tracking workarounds in [`ArticleRepository`](../../src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Infrastructure/Articles/ArticleRepository.cs):
  - New `ArticleMedia` must be added explicitly through `AddMedia`, because a client-generated ULID key otherwise makes EF mark the row as Modified.
  - New `MatchReportDetails` need `TrackMatchReportDetails`.
- `CreateArticle` takes `AuthorUserId/FirstName/LastName` from the **request body**, not from claims.
- Only the slug lookup is anonymous, and it returns published articles only. The lookup by id needs `news:read` and returns drafts too.
