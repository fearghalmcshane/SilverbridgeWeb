using System.Net;
using System.Text;
using System.Web;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Components.Fixtures;
using SilverbridgeWeb.WebUI.Pages;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class FixturesTests : IAsyncDisposable
{
    private const string NextYearFixture = """
        {"id":"1","homeTeam":{"name":"Silverbridge Harps"},"awayTeam":{"name":"Cullyhanna"},
         "startDate":"2030-06-01T18:30:00Z","isResult":false,"competition":{"id":"c1","name":"Senior League"}}
        """;

    private const string PostponedFixture = """
        {"id":"0","homeTeam":{"name":"Silverbridge Harps"},"awayTeam":{"name":"Killeavy"},
         "startDate":"2030-05-01T18:30:00Z","isResult":false,"isPostponed":true}
        """;

    private const string AbandonedFixture = """
        {"id":"3","homeTeam":{"name":"Silverbridge Harps"},"awayTeam":{"name":"Mullaghbawn"},
         "startDate":"2030-05-08T18:30:00Z","isResult":false,"isAbandoned":true}
        """;

    private const string StartedFixture = """
        {"id":"4","homeTeam":{"name":"Silverbridge Harps"},"awayTeam":{"name":"Crossmaglen"},
         "startDate":"2020-05-01T18:30:00Z","isResult":false}
        """;

    private const string OldResult = """
        {"id":"2","homeTeam":{"name":"Silverbridge Harps","goals":1,"points":5},"awayTeam":{"name":"Dromintee","goals":0,"points":12},
         "startDate":"2020-09-01T18:30:00Z","isResult":true}
        """;

    private readonly BunitContext _context = new();
    private readonly FakeApi _api = new();
    private readonly HttpClient _client;

    public FixturesTests()
    {
        _client = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(new FoireannApiClient(_client));
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Fact]
    public void ShowsTheNextScheduledGameWhenNothingIsOnThisMonth()
    {
        _api.Respond = query => query["isResult"] == "false" && query["startDateTo"] is null ? [NextYearFixture] : [];

        IRenderedComponent<Fixtures> cut = _context.Render<Fixtures>();

        cut.Find(".fixtures-note").TextContent.Should().Contain("next ones scheduled");
        // 18:30 UTC is 19:30 in Dublin in June.
        cut.Find(".fixture-date").TextContent.Should().Be("Saturday 1 June 2030");
        cut.Find(".fixture-card__time").TextContent.Trim().Should().Be("19:30");
    }

    [Fact]
    public void ShowsGamesInTheUsualDatesWithoutASecondRequest()
    {
        _api.Respond = query => query["isResult"] == "false" ? [NextYearFixture] : [OldResult];

        IRenderedComponent<Fixtures> cut = _context.Render<Fixtures>();

        cut.FindAll(".fixture-card").Should().ContainSingle();
        cut.FindAll(".fixtures-note").Should().BeEmpty();
        _api.RequestCount.Should().Be(2);
    }

    [Fact]
    public void ReportsAFailureInsteadOfAnEmptyList()
    {
        _api.StatusCode = HttpStatusCode.InternalServerError;

        IRenderedComponent<Fixtures> cut = _context.Render<Fixtures>();

        cut.Find(".state-panel").GetAttribute("role").Should().Be("alert");
        cut.Find(".state-panel h2").TextContent.Should().Contain("Fixtures are unavailable");
    }

    [Fact]
    public void SummaryShowsTheNextPlayableFixtureAndLatestResult()
    {
        _api.Respond = query => query["isResult"] == "false" ? [StartedFixture, PostponedFixture, AbandonedFixture, NextYearFixture] : [OldResult];

        IRenderedComponent<MatchSummary> cut = _context.Render<MatchSummary>();

        IReadOnlyList<AngleSharp.Dom.IElement> cards = cut.FindAll(".fixture-card");
        cards.Should().HaveCount(2);
        cards[0].TextContent.Should().Contain("Cullyhanna");
        cards[1].TextContent.Should().Contain("1-05").And.Contain("0-12");
    }

    [Fact]
    public void SummaryLooksPastAPageOfGamesThatAreOff()
    {
        _api.TotalPages = 2;
        _api.Respond = query => (query["isResult"], query["page"]) switch
        {
            ("false", "0") => [PostponedFixture],
            ("false", "1") => [NextYearFixture],
            _ => []
        };

        IRenderedComponent<MatchSummary> cut = _context.Render<MatchSummary>();

        cut.FindAll(".fixture-card").Should().ContainSingle().Which.TextContent.Should().Contain("Cullyhanna");
    }

    [Fact]
    public void SummaryIsLeftOutWhenFixturesAreUnavailable()
    {
        _api.StatusCode = HttpStatusCode.InternalServerError;

        _context.Render<MatchSummary>().Markup.Trim().Should().BeEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        _client.Dispose();
        _api.Dispose();
    }

    private sealed class FakeApi : HttpMessageHandler
    {
        public Func<System.Collections.Specialized.NameValueCollection, string[]> Respond { get; set; } = _ => [];

        public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

        public int TotalPages { get; set; } = 1;

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            string[] fixtures = Respond(HttpUtility.ParseQueryString(request.RequestUri!.Query));
            string body = $$$"""
                {"data":[{{{string.Join(',', fixtures)}}}],"links":{},"page":{"page":0,"size":50,"totalPages":{{{TotalPages}}},"totalElements":{{{fixtures.Length}}}}}
                """;
            return Task.FromResult(new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
