using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Pages.Coaching;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.Coaching;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class CoachingPagesTests : IAsyncDisposable
{
    private static readonly Guid ItemId = Guid.Parse("0198a000-0000-7000-8000-000000000001");

    private readonly BunitContext _context = new();
    private readonly FakeApi _api = new();
    private readonly HttpClient _client;

    public CoachingPagesTests()
    {
        _client = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(new CoachingApiClient(_client));
        _context.Services.AddSingleton(new UsersApiClient(_client));
        _context.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        _context.Services.AddScoped<ProtectedLocalStorage>();
        _context.Services.AddScoped<CoachingFilters>();
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Fact]
    public void Pages_AreForCoachesOnly()
    {
        _api.Permissions = ["users:read"];

        _context.Render<Drills>().Markup.Should().Contain("For coaches only");
        _context.Render<DrillForm>().Markup.Should().Contain("For coaches only");
        _context.Render<Resources>().Markup.Should().Contain("For coaches only");
        _context.Render<Coaches>().Markup.Should().Contain("For coaches only");
        _api.Requests.Should().OnlyContain(request => request == "GET /users/permissions");
    }

    [Fact]
    public void Drills_ShowTheApprovalListOnlyToTheOfficer()
    {
        ViewLabels(_context.Render<Drills>()).Should().Equal("Library", "Mine");

        _api.Permissions = ["coaching:read", "coaching:write", "coaching:manage"];

        ViewLabels(_context.Render<Drills>()).Should().Equal("Library", "Mine", "To approve (2)", "Archived");

        static IEnumerable<string> ViewLabels(IRenderedComponent<Drills> cut) =>
            cut.FindAll(".library-views button").Select(button => button.TextContent.Trim());
    }

    [Fact]
    public void Drills_AskForTheChosenList()
    {
        IRenderedComponent<Drills> cut = _context.Render<Drills>();

        cut.Find($"a[href='/coaching/drills/{ItemId}']").TextContent.Should().Be("Third man run");
        cut.FindAll(".library-views button")[1].Click();

        _api.Requests[^1].Should().Be("GET /coaching/drills?view=Mine&page=1&pageSize=24");
    }

    [Fact]
    public void Drill_OffersOnlyWhatTheApiAllows()
    {
        IRenderedComponent<DrillView> cut = _context.Render<DrillView>(parameters => parameters.Add(page => page.Id, ItemId));

        Buttons(cut).Should().Equal("Copy and adapt");
        cut.Markup.Should().Contain("Age 12 to adult").And.Contain("Passing and kicking, Decision making");
    }

    [Fact]
    public void Drill_SendsTheVersionTheCoachSaw_AndShowsWhyItWasRefused()
    {
        _api.Actions = "0";
        _api.PutStatus = HttpStatusCode.Conflict;
        IRenderedComponent<DrillView> cut = _context.Render<DrillView>(parameters => parameters.Add(page => page.Id, ItemId));

        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Send for approval").Click();

        _api.Bodies.Should().ContainSingle().Which.Should().Be("""{"action":0,"note":null,"version":3}""");
        cut.Find("[role=alert]").TextContent.Should().Contain("Someone else changed this");
    }

    [Fact]
    public void Drill_LoadsAgainWhenOnlyTheAddressChanges()
    {
        var other = Guid.Parse("0198a000-0000-7000-8000-000000000002");
        IRenderedComponent<DrillView> cut = _context.Render<DrillView>(parameters => parameters.Add(page => page.Id, ItemId));

        cut.Render(parameters => parameters.Add(page => page.Id, other));
        cut.Render(parameters => parameters.Add(page => page.Id, other));

        _api.Requests.Where(request => request.Contains("/drills/", StringComparison.Ordinal))
            .Should().Equal($"GET /coaching/drills/{ItemId}", $"GET /coaching/drills/{other}");
    }

    [Fact]
    public void EditForm_IsEmptyAgainForANewDrill()
    {
        _api.CanEdit = true;
        IRenderedComponent<DrillForm> cut = _context.Render<DrillForm>(parameters => parameters.Add(page => page.Id, ItemId));
        cut.Find("input").GetAttribute("value").Should().Be("Third man run");

        cut.Render(parameters => parameters.Add(page => page.Id, null));

        cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        cut.Markup.Should().Contain("Save draft");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Timeout_OffersToTryAgain(bool isFromRetries)
    {
        _api.Failure = isFromRetries ? new Polly.Timeout.TimeoutRejectedException() : new TaskCanceledException();
        IRenderedComponent<DrillView> cut = _context.Render<DrillView>(parameters => parameters.Add(page => page.Id, ItemId));
        cut.Markup.Should().Contain("Something went wrong");

        _api.Failure = null;
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Try again").Click();

        cut.Markup.Should().Contain("Third man run");
    }

    [Fact]
    public async Task ClearingTheFilters_ForgetsTheTeamOnBothPages()
    {
        CoachingFilters filters = _context.Services.GetRequiredService<CoachingFilters>();
        (filters.Drills.Age, filters.Resources.Age) = (14, 14);
        _api.IsLibraryEmpty = true;
        IRenderedComponent<Drills> cut = _context.Render<Drills>();

        await cut.FindAll("button").Single(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        filters.Drills.Age.Should().BeNull();
        filters.Resources.Age.Should().BeNull();
    }

    [Fact]
    public void NewDrill_SaysWhatIsMissingInsteadOfSaving()
    {
        IRenderedComponent<DrillForm> cut = _context.Render<DrillForm>();

        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Save draft").Click();

        cut.Find("[role=alert]").TextContent.Should().Contain("Give the drill a name");
        _api.Bodies.Should().BeEmpty();
    }

    [Fact]
    public void EditDrill_IsNotOfferedForSomeoneElsesDrill()
    {
        IRenderedComponent<DrillForm> cut = _context.Render<DrillForm>(parameters => parameters.Add(page => page.Id, ItemId));

        cut.Markup.Should().Contain("We couldn't find that", "the API would refuse the change");
    }

    [Fact]
    public async Task Coaches_AreAddedBySearching()
    {
        _api.Permissions = ["users:coaches:manage"];
        IRenderedComponent<Coaches> cut = _context.Render<Coaches>();
        cut.Markup.Should().Contain("0 coaches");

        MudTextField<string> search = cut.FindComponent<MudTextField<string>>().Instance;
        await cut.InvokeAsync(() => search.ValueChanged.InvokeAsync("nia"));
        await cut.Find("[aria-label='Make Niamh Byrne a coach']").ClickAsync();

        _api.Requests.Should().Contain("GET /users/coaches?search=nia").And.Contain($"PUT /users/coaches/{ItemId}");
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("[click](javascript:alert(1))")]
    [InlineData("<javascript:alert(1)>")]
    [InlineData("[ref]\n\n[ref]: javascript:alert(1)")]
    [InlineData("![photo](data:image/svg+xml;base64,AAAA)")]
    [InlineData("# Title {onclick=alert(1)}")]
    public void Guide_CannotRunScripts(string markdown)
    {
        IRenderedComponent<IComponent> cut = _context.Render(builder => builder.AddMarkupContent(0, GuideRenderer.Render(markdown)));

        cut.FindAll("script, [onerror], [onclick]").Should().BeEmpty();
        cut.FindAll("a, img").Select(element => element.GetAttribute("href") ?? element.GetAttribute("src"))
            .Should().OnlyContain(url => string.IsNullOrEmpty(url));
    }

    [Fact]
    public void Guide_KeepsNormalFormattingUnderThePageTitle()
    {
        GuideRenderer.Render("# Before a match\n\n- **Eat** [early](https://example.test/food)")
            .Should().Contain("<h2>Before a match</h2>").And.Contain("<strong>Eat</strong>").And.Contain("href=\"https://example.test/food\"");
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        _client.Dispose();
        _api.Dispose();
    }

    private static IEnumerable<string> Buttons<T>(IRenderedComponent<T> cut)
        where T : IComponent =>
        cut.FindAll(".publication-panel__actions .mud-button-root").Select(button => button.TextContent.Trim());

    private sealed class FakeApi : HttpMessageHandler
    {
        public string[] Permissions { get; set; } = ["coaching:read", "coaching:write"];

        public string Actions { get; set; } = string.Empty;

        public bool CanEdit { get; set; }

        public bool IsLibraryEmpty { get; set; }

        public Exception? Failure { get; set; }

        public HttpStatusCode PutStatus { get; set; } = HttpStatusCode.NoContent;

        public List<string> Requests { get; } = [];

        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            Requests.Add($"{request.Method} {request.RequestUri.PathAndQuery}");

            if (Failure is not null)
            {
                throw Failure;
            }

            if (request.Method != HttpMethod.Get)
            {
                if (request.Content is not null)
                {
                    Bodies.Add(await request.Content.ReadAsStringAsync(cancellationToken));
                }

                return Json(PutStatus, """{"detail":"Someone else changed this since you opened it."}""");
            }

            bool isSearch = request.RequestUri.Query.Length > 0;

            return Json(HttpStatusCode.OK, path switch
            {
                "/users/permissions" => $$"""{"permissions":{{JsonSerializer.Serialize(Permissions)}}}""",
                "/users/coaches" => isSearch
                    ? $$"""[{"id":"{{ItemId}}","email":"n@example.test","firstName":"Niamh","lastName":"Byrne","isCoach":false}]"""
                    : "[]",
                "/coaching/drills" when IsLibraryEmpty => """{"items":[],"totalCount":0,"page":1,"pageSize":24,"awaitingReview":0}""",
                "/coaching/drills" => $$"""
                    {"items":[{"id":"{{ItemId}}","title":"Third man run","summary":"Support play","section":1,"focus":16,"minAge":12,"maxAge":21,
                      "durationMinutes":10,"minPlayers":6,"status":2,"authorName":"Pat","diagram":null}],
                     "totalCount":1,"page":1,"pageSize":24,"awaitingReview":{{(Permissions.Contains("coaching:manage") ? 2 : 0)}} }
                    """,
                _ => $$"""
                    {"id":"{{ItemId}}","content":{"title":"Third man run","summary":"Support play","section":1,"setting":0,"focus":4112,
                      "audience":{"code":1,"group":0,"minAge":12,"maxAge":21},"durationMinutes":10,"minPlayers":6,"diagram":null},
                     "publication":{"status":0,"authorName":"Pat","version":3,"updatedAtUtc":"2026-12-29T20:00:00Z",
                      "canEdit":{{(CanEdit ? "true" : "false")}},"canDelete":false,"actions":[{{Actions}}]}
                    }
                    """
            });
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
