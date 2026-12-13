using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SilverbridgeWeb.MobileUI.Services;

internal sealed class PublicApiClient(HttpClient httpClient)
{
    public async Task<NewsArticlesResponse> GetArticlesAsync(
        Uri apiBaseAddress,
        int page,
        CancellationToken cancellationToken = default)
    {
        Uri requestUri = new(apiBaseAddress, $"news/articles?page={page}&pageSize=8");
        NewsArticlesResponse? response = await httpClient.GetFromJsonAsync<NewsArticlesResponse>(
            requestUri, cancellationToken);

        if (response?.Articles is null || response.TotalCount < 0 ||
            response.Articles.Any(article => article is null || !article.IsValid()))
        {
            throw new JsonException("The response did not contain a valid news list.");
        }

        return response;
    }

    public async Task<NewsArticle> GetArticleAsync(
        Uri apiBaseAddress,
        string slug,
        CancellationToken cancellationToken = default)
    {
        Uri requestUri = new(apiBaseAddress, $"news/articles/{Uri.EscapeDataString(slug)}");
        NewsArticle? article = await httpClient.GetFromJsonAsync<NewsArticle>(requestUri, cancellationToken);

        if (article is null || !article.IsValid())
        {
            throw new JsonException("The response did not contain a valid news article.");
        }

        return article;
    }

    public async Task<IReadOnlyCollection<string>> GetPermissionsAsync(Uri apiBaseAddress, string accessToken)
    {
        Uri requestUri = new(apiBaseAddress, "users/permissions");
        using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using HttpResponseMessage response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        UserPermissionsResponse? permissions =
            await response.Content.ReadFromJsonAsync<UserPermissionsResponse>();

        return permissions?.Permissions ?? throw new JsonException("The response did not contain permissions.");
    }
}

internal sealed record NewsArticlesResponse(
    [property: JsonRequired] int TotalCount,
    [property: JsonRequired] IReadOnlyList<NewsArticleSummary> Articles);

internal sealed record NewsArticleSummary(
    Guid Id,
    string CategoryName,
    string Title,
    string Slug,
    string Summary,
    DateTimeOffset? PublishedAtUtc,
    string? FeaturedImageUrl)
{
    public bool IsValid() =>
        Id != Guid.Empty && !string.IsNullOrWhiteSpace(CategoryName) &&
        !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Slug) && Summary is not null;
}

internal sealed record NewsArticle(
    string CategoryName,
    string Title,
    string Slug,
    string Summary,
    string Content,
    string AuthorFirstName,
    string AuthorLastName,
    DateTimeOffset? PublishedAtUtc,
    IReadOnlyList<NewsArticleMedia> Media,
    NewsMatchReport? MatchReport)
{
    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(CategoryName) && !string.IsNullOrWhiteSpace(Title) &&
        !string.IsNullOrWhiteSpace(Slug) && Summary is not null && Content is not null &&
        AuthorFirstName is not null && AuthorLastName is not null && Media is not null &&
        Media.All(media => media is not null && media.IsValid()) &&
        (MatchReport is null || MatchReport.IsValid());
}

internal sealed record NewsArticleMedia(
    Guid MediaId,
    string BlobUrl,
    string MediaType,
    string? AltText,
    int DisplayOrder)
{
    public bool IsValid() =>
        MediaId != Guid.Empty && !string.IsNullOrWhiteSpace(BlobUrl) &&
        !string.IsNullOrWhiteSpace(MediaType);
}

internal sealed record NewsMatchReport(
    string HomeTeam,
    string AwayTeam,
    [property: JsonRequired] int HomeGoals,
    [property: JsonRequired] int HomePoints,
    [property: JsonRequired] int AwayGoals,
    [property: JsonRequired] int AwayPoints,
    string? Competition,
    string? Venue,
    DateTimeOffset? MatchDateUtc)
{
    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(HomeTeam) && !string.IsNullOrWhiteSpace(AwayTeam) &&
        HomeGoals >= 0 && HomePoints >= 0 && AwayGoals >= 0 && AwayPoints >= 0;
}

internal sealed record UserPermissionsResponse(IReadOnlyCollection<string> Permissions);
