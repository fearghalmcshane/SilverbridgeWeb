using System.Net;
using System.Text;
using System.Text.Json;
using SilverbridgeWeb.MobileUI.Services;

namespace SilverbridgeWeb.MobileUI.Tests;

public sealed class PublicApiClientTests
{
    private static readonly Uri BaseAddress = new("https://api.example.test/");

    [Fact]
    public async Task GetArticlesRequestsTheSelectedPageAndReturnsNews()
    {
        using StubHandler handler = new("""
            {"totalCount":17,"articles":[{"id":"019fc99d-9d32-1a79-e098-dd4873aa9f0c",
            "categoryName":"Club news","title":"A story","slug":"a-story","summary":"Summary",
            "publishedAtUtc":"2026-07-01T23:30:00Z","featuredImageUrl":null}]}
            """);
        using HttpClient http = new(handler);
        PublicApiClient client = new(http);

        NewsArticlesResponse result = await client.GetArticlesAsync(BaseAddress, 2, TestContext.Current.CancellationToken);

        Assert.Equal("/news/articles?page=2&pageSize=8", handler.RequestUri?.PathAndQuery);
        Assert.Equal(17, result.TotalCount);
        Assert.Equal("A story", Assert.Single(result.Articles).Title);
    }

    [Fact]
    public async Task GetArticleEscapesSlugAndReturnsMediaAndMatchReport()
    {
        using StubHandler handler = new("""
            {"categoryName":"Match Reports","title":"Final","slug":"final","summary":"A match",
            "content":"A report\n\nNext paragraph","authorFirstName":"Club","authorLastName":"Reporter",
            "publishedAtUtc":null,"media":[{"mediaId":"019fc99d-9d32-1a79-e098-dd4873aa9f0c",
            "blobUrl":"https://example.test/photo.jpg","mediaType":"image","altText":"Players","displayOrder":0}],
            "matchReport":{"homeTeam":"Harps","awayTeam":"Visitors","homeGoals":2,"homePoints":12,
            "awayGoals":1,"awayPoints":9,"competition":"League","venue":null,"matchDateUtc":null}}
            """);
        using HttpClient http = new(handler);
        PublicApiClient client = new(http);

        NewsArticle result = await client.GetArticleAsync(BaseAddress, "news / story", TestContext.Current.CancellationToken);

        Assert.Equal("/news/articles/news%20%2F%20story", handler.RequestUri?.AbsolutePath);
        Assert.Contains("Next paragraph", result.Content, StringComparison.Ordinal);
        Assert.Equal("Players", Assert.Single(result.Media).AltText);
        Assert.Equal(12, result.MatchReport?.HomePoints);
    }

    [Theory]
    [InlineData("""{"totalCount":1,"articles":null}""")]
    [InlineData("""{"articles":[]}""")]
    [InlineData("""{"totalCount":-1,"articles":[]}""")]
    [InlineData("""{"totalCount":1,"articles":[{}]}""")]
    public async Task GetArticlesRejectsInvalidResponses(string json)
    {
        using StubHandler handler = new(json);
        using HttpClient http = new(handler);
        PublicApiClient client = new(http);

        await Assert.ThrowsAsync<JsonException>(() => client.GetArticlesAsync(BaseAddress, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetArticleRejectsMissingContent()
    {
        using StubHandler handler = new("""
            {"categoryName":"Club","title":"Story","slug":"story","summary":"Summary",
            "authorFirstName":"Club","authorLastName":"Reporter","publishedAtUtc":null,"media":[]}
            """);
        using HttpClient http = new(handler);
        PublicApiClient client = new(http);

        await Assert.ThrowsAsync<JsonException>(() => client.GetArticleAsync(BaseAddress, "story", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetArticlePreservesNotFoundStatus()
    {
        using StubHandler handler = new(string.Empty, HttpStatusCode.NotFound);
        using HttpClient http = new(handler);
        PublicApiClient client = new(http);

        HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetArticleAsync(BaseAddress, "missing", TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task NewsRequestHonoursCancellation()
    {
        using StubHandler handler = new("{}");
        using HttpClient http = new(handler);
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();
        PublicApiClient client = new(http);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetArticlesAsync(BaseAddress, 1, cancellation.Token));
    }

    private sealed class StubHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
