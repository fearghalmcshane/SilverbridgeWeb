using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Pages.Admin.Social;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class SocialPostPagesTests : IAsyncDisposable
{
    private static readonly Guid RequestId = Guid.Parse("0198a000-0000-7000-8000-000000000001");
    private static readonly Guid PostId = Guid.Parse("0198a000-0000-7000-8000-000000000002");
    private static readonly Guid OtherRequestId = Guid.Parse("0198a000-0000-7000-8000-000000000003");

    private readonly BunitContext _context = new();
    private readonly FakeApi _api = new();
    private readonly HttpClient _client;

    public SocialPostPagesTests()
    {
        _client = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(new SocialApiClient(_client));
        _context.Services.AddSingleton(new UsersApiClient(_client));
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Fact]
    public void ReviewApprovesTheVersionOnThePage()
    {
        IRenderedComponent<ReviewSocialPost> cut = RenderReview();

        cut.Find("textarea").GetAttribute("value").Should().Be("Bingo on Friday");
        Button(cut, "Approve").Click();

        _api.Puts.Should().ContainSingle().Which.Should().Be(($"/social/posts/{PostId}/approve", """{"version":3}"""));
    }

    [Fact]
    public void ReviewSavesAnEditBeforeItCanBeApproved()
    {
        IRenderedComponent<ReviewSocialPost> cut = RenderReview();

        cut.Find("textarea").Input("Bingo, Friday 8pm");

        cut.FindAll("button").Should().NotContain(b => b.TextContent.Trim() == "Approve");
        Button(cut, "Save changes").Click();

        _api.Puts.Should().ContainSingle().Which.Should()
            .Be(($"/social/posts/{PostId}", """{"content":"Bingo, Friday 8pm","version":3}"""));
    }

    [Fact]
    public void ReviewKeepsUnsavedTextWhenSavingFails()
    {
        _api.PutStatus = HttpStatusCode.Conflict;
        IRenderedComponent<ReviewSocialPost> cut = RenderReview();

        cut.Find("textarea").Input("Mine");
        Button(cut, "Save changes").Click();

        cut.Find("[role=alert]").TextContent.Should().Contain("Someone else changed this post.");
        cut.Find("textarea").GetAttribute("value").Should().Be("Mine");
    }

    [Fact]
    public void ReviewKeepsSavedText_WhenThePageCannotRefresh()
    {
        IRenderedComponent<ReviewSocialPost> cut = RenderReview();
        _api.FailGetsAfterPut = true;

        cut.Find("textarea").Input("Mine");
        Button(cut, "Save changes").Click();

        cut.Find("[role=alert]").TextContent.Should().Contain("Reload the page");
        cut.Find("textarea").GetAttribute("value").Should().Be("Mine");
    }

    [Fact]
    public void ReviewShowsTheNewRequest_WhenTheAddressChanges()
    {
        IRenderedComponent<ReviewSocialPost> cut = RenderReview();
        cut.Find("textarea").Input("Unsaved");

        cut.Render(parameters => parameters.Add(page => page.Id, OtherRequestId));

        cut.WaitForAssertion(() => cut.Find("textarea").GetAttribute("value").Should().Be("Quiz on Saturday"));
        cut.FindAll("button").Select(b => b.TextContent.Trim()).Should().NotContain("Save changes");
    }

    [Fact]
    public void ReviewHidesApprovalFromSomeoneWhoCannotApprove()
    {
        _api.Permissions = ["social:read", "social:write"];

        IRenderedComponent<ReviewSocialPost> cut = RenderReview();

        cut.FindAll("button").Select(b => b.TextContent.Trim()).Should().NotContain(["Approve", "Reject"]);
    }

    [Fact]
    public async Task NewPostNeedsATypeAndAPhotoForInstagram()
    {
        IRenderedComponent<NewSocialPost> cut = _context.Render<NewSocialPost>();

        await cut.Find("textarea").InputAsync(new ChangeEventArgs { Value = "Bingo on Friday" });
        Button(cut, "Write drafts").HasAttribute("disabled").Should().BeTrue();

        await ChooseTypeAsync(cut, SocialPostType.Event);
        Button(cut, "Write drafts").HasAttribute("disabled").Should().BeFalse();

        await cut.FindAll("fieldset input[type=checkbox]")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        Button(cut, "Write drafts").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task NewPostShowsAnExampleForTheType_AndNoToneForBadNews()
    {
        IRenderedComponent<NewSocialPost> cut = _context.Render<NewSocialPost>();

        await ChooseTypeAsync(cut, SocialPostType.Greeting);
        cut.Markup.Should().Contain("Christmas message").And.Contain("Tone (optional)");

        await ChooseTypeAsync(cut, SocialPostType.Bereavement);
        cut.Markup.Should().Contain("Funeral arrangements").And.NotContain("Tone (optional)");
    }

    [Fact]
    public void ListRefusesSomeoneWithoutPermission()
    {
        _api.Permissions = [];

        IRenderedComponent<SocialPosts> cut = _context.Render<SocialPosts>();

        cut.Markup.Should().Contain("Access unavailable");
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        _client.Dispose();
        _api.Dispose();
    }

    private IRenderedComponent<ReviewSocialPost> RenderReview() =>
        _context.Render<ReviewSocialPost>(parameters => parameters.Add(page => page.Id, RequestId));

    private static Task ChooseTypeAsync(IRenderedComponent<NewSocialPost> cut, SocialPostType type)
    {
        MudSelect<SocialPostType?> select = cut.FindComponent<MudSelect<SocialPostType?>>().Instance;
        return cut.InvokeAsync(() => select.ValueChanged.InvokeAsync(type));
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<IComponent> cut, string text) =>
        cut.FindAll("button").Single(b => b.TextContent.Trim() == text);

    private sealed class FakeApi : HttpMessageHandler
    {
        public string[] Permissions { get; set; } = ["social:read", "social:write", "social:approve"];

        public HttpStatusCode PutStatus { get; set; } = HttpStatusCode.NoContent;

        public List<(string Path, string Body)> Puts { get; } = [];

        public bool FailGetsAfterPut { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Put)
            {
                Puts.Add((request.RequestUri!.AbsolutePath, await request.Content!.ReadAsStringAsync(cancellationToken)));
                return Json(PutStatus, """{"detail":"Someone else changed this post."}""");
            }

            if (!request.RequestUri!.AbsolutePath.StartsWith("/social", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, $$"""{"permissions":{{JsonSerializer.Serialize(Permissions)}}}""");
            }

            if (FailGetsAfterPut && Puts.Count > 0)
            {
                return Json(HttpStatusCode.ServiceUnavailable, "{}");
            }

            bool isOther = request.RequestUri.AbsolutePath.Contains(OtherRequestId.ToString(), StringComparison.Ordinal);
            string content = isOther ? "Quiz on Saturday" : "Bingo on Friday";

            return Json(HttpStatusCode.OK, $$"""
                {"id":"{{(isOther ? OtherRequestId : RequestId)}}","type":6,"brief":"Bingo","hasImage":false,"requestedByName":"Pat","createdAtUtc":"2026-12-16T20:00:00Z",
                 "posts":[{"id":"{{PostId}}","channel":0,"status":2,"content":"{{content}}","version":3,"maxLength":5000}]}
                """);
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
