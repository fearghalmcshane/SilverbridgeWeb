using System.Globalization;
using System.Text.Json.Serialization;

namespace SilverbridgeWeb.WebUI.Services.ApiClients;

internal sealed class FoireannApiClient(HttpClient httpClient) : IApiClient
{
    private const int PageSize = 50;
    private const int FallbackSize = 10;
    private const string SoonestFirst = "startDate,asc";
    private const string LatestFirst = "startDate,desc";

    private static string EndOfToday => ClubTime.ToUtcIso(ClubTime.Today.AddDays(1).AddSeconds(-1));

    public string BaseEndpoint => "/foireann";

    public async Task<FoireannPagedResponse<FoireannCompetitionDto>?> GetCompetitionsAsync(
        string? activity = null,
        string? grade = null,
        string? season = null,
        string? format = null,
        string? additionalType = null,
        string? ownerId = null,
        string? search = null,
        int page = 0,
        int size = 20,
        string? sort = null,
        CancellationToken cancellationToken = default)
    {
        string url = BuildUrl($"{BaseEndpoint}/competitions", [
            ("activity", activity),
            ("grade", grade),
            ("season", season),
            ("format", format),
            ("additionalType", additionalType),
            ("ownerId", ownerId),
            ("search", search),
            ("page", page.ToString(CultureInfo.InvariantCulture)),
            ("size", size.ToString(CultureInfo.InvariantCulture)),
            ("sort", sort)
        ]);

        return await httpClient.GetFromJsonAsync<FoireannPagedResponse<FoireannCompetitionDto>>(url, cancellationToken);
    }

    public async Task<FoireannPagedResponse<FoireannFixtureDto>?> GetFixturesAsync(
        bool? isResult = null,
        string? startDateFrom = null,
        string? startDateTo = null,
        string? competitionId = null,
        string? activity = null,
        string? grade = null,
        string? search = null,
        int page = 0,
        int size = 20,
        string? sort = null,
        CancellationToken cancellationToken = default)
    {
        string url = BuildUrl($"{BaseEndpoint}/fixtures", [
            ("isResult", isResult?.ToString().ToLowerInvariant()),
            ("startDateFrom", startDateFrom),
            ("startDateTo", startDateTo),
            ("competitionId", competitionId),
            ("activity", activity),
            ("grade", grade),
            ("search", search),
            ("page", page.ToString(CultureInfo.InvariantCulture)),
            ("size", size.ToString(CultureInfo.InvariantCulture)),
            ("sort", sort)
        ]);

        return await httpClient.GetFromJsonAsync<FoireannPagedResponse<FoireannFixtureDto>>(url, cancellationToken);
    }

    /// <summary>
    /// Fixtures in the next 31 days or, when there are none (off-season), the next ones scheduled whatever their date.
    /// </summary>
    public async Task<FixtureListing> GetUpcomingAsync(
        string? competitionId,
        string? activity,
        int page,
        CancellationToken cancellationToken = default)
    {
        DateTime today = ClubTime.Today;
        FoireannPagedResponse<FoireannFixtureDto>? window = await GetFixturesAsync(
            isResult: false,
            startDateFrom: ClubTime.ToUtcIso(today),
            startDateTo: ClubTime.ToUtcIso(today.AddDays(31).AddSeconds(-1)),
            competitionId: competitionId,
            activity: activity,
            page: page,
            size: PageSize,
            sort: SoonestFirst,
            cancellationToken: cancellationToken);

        if (page > 0 || window?.Data.Count > 0)
        {
            return new FixtureListing(window?.Data ?? [], window?.Page.TotalPages ?? 0, IsFallback: false);
        }

        FoireannPagedResponse<FoireannFixtureDto>? next = await GetFixturesAsync(
            isResult: false,
            startDateFrom: ClubTime.ToUtcIso(today),
            competitionId: competitionId,
            activity: activity,
            size: FallbackSize,
            sort: SoonestFirst,
            cancellationToken: cancellationToken);

        return new FixtureListing(next?.Data ?? [], TotalPages: 1, IsFallback: true);
    }

    /// <summary>
    /// Results from the last 14 days or, when there are none (off-season), the most recent ones whatever their date.
    /// </summary>
    public async Task<FixtureListing> GetRecentResultsAsync(
        string? competitionId,
        string? activity,
        int page,
        CancellationToken cancellationToken = default)
    {
        DateTime today = ClubTime.Today;
        FoireannPagedResponse<FoireannFixtureDto>? window = await GetFixturesAsync(
            isResult: true,
            startDateFrom: ClubTime.ToUtcIso(today.AddDays(-14)),
            startDateTo: EndOfToday,
            competitionId: competitionId,
            activity: activity,
            page: page,
            size: PageSize,
            sort: LatestFirst,
            cancellationToken: cancellationToken);

        if (page > 0 || window?.Data.Count > 0)
        {
            return new FixtureListing(window?.Data ?? [], window?.Page.TotalPages ?? 0, IsFallback: false);
        }

        FoireannPagedResponse<FoireannFixtureDto>? latest = await GetFixturesAsync(
            isResult: true,
            startDateTo: EndOfToday,
            competitionId: competitionId,
            activity: activity,
            size: FallbackSize,
            sort: LatestFirst,
            cancellationToken: cancellationToken);

        return new FixtureListing(latest?.Data ?? [], TotalPages: 1, IsFallback: true);
    }

    public async Task<FoireannFixtureDto?> GetNextFixtureAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        // The API caches by query, so ask from midnight and skip today's started games here.
        string startOfToday = ClubTime.ToUtcIso(ClubTime.Today);
        FoireannPagedResponse<FoireannFixtureDto>? response;
        int page = 0;

        do
        {
            response = await GetFixturesAsync(
                isResult: false,
                startDateFrom: startOfToday,
                page: page,
                size: FallbackSize,
                sort: SoonestFirst,
                cancellationToken: cancellationToken);

            FoireannFixtureDto? next = response?.Data.FirstOrDefault(fixture =>
                fixture.StartDate > now && fixture.IsPostponed != true && fixture.IsAbandoned != true);
            if (next is not null)
            {
                return next;
            }

            page++;
        }
        while (response is { Data.Count: > 0 } && page < response.Page.TotalPages);

        return null;
    }

    public async Task<FoireannFixtureDto?> GetLatestResultAsync(CancellationToken cancellationToken = default)
    {
        FoireannPagedResponse<FoireannFixtureDto>? response = await GetFixturesAsync(
            isResult: true,
            startDateTo: EndOfToday,
            size: 1,
            sort: LatestFirst,
            cancellationToken: cancellationToken);

        return response is { Data: [FoireannFixtureDto latest, ..] } ? latest : null;
    }

    private static string BuildUrl(string path, (string Key, string? Value)[] parameters)
    {
        List<string> queryParams = [];

        foreach ((string key, string? value) in parameters)
        {
            if (!string.IsNullOrEmpty(value))
            {
                queryParams.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
            }
        }

        return queryParams.Count > 0 ? $"{path}?{string.Join('&', queryParams)}" : path;
    }
}

/// <param name="Fixtures">The games, in date order.</param>
/// <param name="TotalPages">Pages available for the same query.</param>
/// <param name="IsFallback">True when nothing fell inside the usual dates and these are the nearest games outside them.</param>
internal sealed record FixtureListing(IReadOnlyList<FoireannFixtureDto> Fixtures, long TotalPages, bool IsFallback);

#pragma warning disable CA1515, CA1054, CA1056 // Component parameters must be public, so the types they carry are too.
// Response DTOs matching the backend API shape

internal sealed record FoireannPagedResponse<T>(
    [property: JsonPropertyName("data")] IReadOnlyList<T> Data,
    [property: JsonPropertyName("links")] FoireannPaginationLinks Links,
    [property: JsonPropertyName("page")] FoireannPageInfo Page);

internal sealed record FoireannPageInfo(
    [property: JsonPropertyName("page")] long Page,
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("totalPages")] long TotalPages,
    [property: JsonPropertyName("totalElements")] long TotalElements);

internal sealed record FoireannPaginationLinks(
    [property: JsonPropertyName("self")] FoireannLinkRef? Self,
    [property: JsonPropertyName("first")] FoireannLinkRef? First,
    [property: JsonPropertyName("next")] FoireannLinkRef? Next,
    [property: JsonPropertyName("prev")] FoireannLinkRef? Prev,
    [property: JsonPropertyName("last")] FoireannLinkRef? Last);

internal sealed record FoireannLinkRef(
    [property: JsonPropertyName("href")] string? Href);

public sealed record FoireannCompetitionDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("legalName")] string? LegalName,
    [property: JsonPropertyName("sponsor")] string? Sponsor,
    [property: JsonPropertyName("additionalType")] string? AdditionalType,
    [property: JsonPropertyName("format")] string? Format,
    [property: JsonPropertyName("activity")] string? Activity,
    [property: JsonPropertyName("grade")] string? Grade,
    [property: JsonPropertyName("gender")] string? Gender,
    [property: JsonPropertyName("ageLevel")] string? AgeLevel,
    [property: JsonPropertyName("season")] string? Season,
    [property: JsonPropertyName("status")] string? Status);

public sealed record FoireannFixtureDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("homeTeam")] FoireannTeamDto? HomeTeam,
    [property: JsonPropertyName("homeTeamFallbackName")] string? HomeTeamFallbackName,
    [property: JsonPropertyName("awayTeam")] FoireannTeamDto? AwayTeam,
    [property: JsonPropertyName("awayTeamFallbackName")] string? AwayTeamFallbackName,
    [property: JsonPropertyName("startDate")] DateTimeOffset? StartDate,
    [property: JsonPropertyName("isResult")] bool IsResult,
    [property: JsonPropertyName("round")] string? Round,
    [property: JsonPropertyName("refereeName")] string? RefereeName,
    [property: JsonPropertyName("notes")] string? Notes,
    [property: JsonPropertyName("isPostponed")] bool? IsPostponed,
    [property: JsonPropertyName("isRescheduled")] bool? IsRescheduled,
    [property: JsonPropertyName("isReplay")] bool? IsReplay,
    [property: JsonPropertyName("isAbandoned")] bool? IsAbandoned,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("place")] FoireannPlaceDto? Place,
    [property: JsonPropertyName("owner")] FoireannOwnerDto? Owner,
    [property: JsonPropertyName("division")] FoireannDivisionDto? Division,
    [property: JsonPropertyName("competition")] FoireannCompetitionDto? Competition);

public sealed record FoireannTeamDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("designation")] string? Designation,
    [property: JsonPropertyName("goals")] int? Goals,
    [property: JsonPropertyName("points")] int? Points,
    [property: JsonPropertyName("penalties")] int? Penalties,
    [property: JsonPropertyName("isBye")] bool? IsBye,
    [property: JsonPropertyName("isConceded")] bool? IsConceded,
    [property: JsonPropertyName("logo")] string? Logo);

public sealed record FoireannPlaceDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("latitude")] double? Latitude,
    [property: JsonPropertyName("longitude")] double? Longitude);

public sealed record FoireannOwnerDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name);

public sealed record FoireannDivisionDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("abbreviatedName")] string? AbbreviatedName,
    [property: JsonPropertyName("format")] string? Format);
