using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Components.News;
using SilverbridgeWeb.WebUI.Layout;
using SilverbridgeWeb.WebUI.Pages;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.ScoreConnect;
using SilverbridgeWeb.WebUI.Services.Site;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class SiteLayoutTests : IAsyncDisposable
{
    private readonly BunitContext _context = new();
    private readonly SiteOptions _siteOptions = new();

    public SiteLayoutTests()
    {
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(Options.Create(_siteOptions));
        _context.Services.AddSingleton<ILiveScoreStatusProvider>(new NoGameProvider());
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DrawerShowsBookingsOnlyWithPermission(bool canViewBookings)
    {
        IRenderedComponent<NavMenu> cut = _context.Render<NavMenu>(parameters => parameters
            .Add(menu => menu.CanViewBookings, canViewBookings));

        cut.FindAll("a[href='/facility-bookings']").Should().HaveCount(canViewBookings ? 1 : 0);
        cut.FindAll("a[href='/committee']").Should().ContainSingle();
        cut.Markup.Should().NotContain("Member area");
    }

    [Theory]
    [InlineData("Administrator", 5)]
    [InlineData("Communications Officer", 3)]
    [InlineData("Treasurer", 1)]
    [InlineData("Member", 0)]
    public void DrawerShowsTheAdminLinksForTheRole(string role, int expectedLinks)
    {
        IRenderedComponent<NavMenu> cut = _context.Render<NavMenu>(parameters => parameters
            .Add(menu => menu.Roles, [role]));

        cut.FindAll("a[href^='/admin/']").Should().HaveCount(expectedLinks);
    }

    [Theory]
    [InlineData("Administrator", 3)]
    [InlineData("Coaching Officer", 3)]
    [InlineData("Coach", 2)]
    [InlineData("Member", 0)]
    public void DrawerShowsTheCoachingLinksForTheRole(string role, int expectedLinks)
    {
        IRenderedComponent<NavMenu> cut = _context.Render<NavMenu>(parameters => parameters
            .Add(menu => menu.Roles, [role]));

        cut.FindAll("a[href^='/coaching/']").Should().HaveCount(expectedLinks);
    }

    [Fact]
    public void DesktopNavMarksAdminOnPagesBelowAnAdminLink()
    {
        _context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/admin/news/create");

        IRenderedComponent<DesktopNav> cut = _context.Render<DesktopNav>(parameters => parameters
            .Add(nav => nav.Roles, ["Treasurer", "Communications Officer"]));

        cut.Find(".desktop-nav__group--current").TextContent.Should().Contain("Admin");
    }

    [Fact]
    public void DesktopNavMarksTheGroupOfTheCurrentPage()
    {
        IRenderedComponent<DesktopNav> cut = _context.Render<DesktopNav>();
        cut.FindAll(".desktop-nav__group--current").Should().BeEmpty();

        _context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/committee");

        cut.WaitForAssertion(() =>
            cut.Find(".desktop-nav__group--current").TextContent.Should().Contain("Our club"));
    }

    [Theory]
    [InlineData("club@example.test", 1)]
    [InlineData("", 0)]
    public void ContactPageOffersEmailOnlyWhenConfigured(string address, int expectedLinks)
    {
        _siteOptions.ContactEmail = address;

        IRenderedComponent<Contact> cut = _context.Render<Contact>();

        cut.FindAll("a[href^='mailto:']").Should().HaveCount(expectedLinks);
        cut.FindAll("form").Should().BeEmpty();
        cut.FindAll("h1").Should().ContainSingle();
    }

    [Fact]
    public void NewsCardHasOneLinkAndShowsTheWholePicture()
    {
        var article = new NewsArticleSummaryResponse(
            Id: Guid.Empty,
            CategoryId: Guid.Empty,
            CategoryName: "Club news",
            Title: "Shield win",
            Slug: "shield-win",
            Summary: "Summary",
            Status: NewsArticleStatus.Published,
            PublishedAtUtc: new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc),
            CreatedAtUtc: new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc),
            UpdatedAtUtc: null,
            AuthorFirstName: "A",
            AuthorLastName: "B",
            ArticleType: NewsArticleType.Standard,
            HomeTeam: null,
            AwayTeam: null,
            Competition: null,
            HomeGoals: null,
            HomePoints: null,
            AwayGoals: null,
            AwayPoints: null,
            FeaturedImageUrl: "/images/shield.jpg");

        IRenderedComponent<NewsCard> cut = _context.Render<NewsCard>(parameters => parameters
            .Add(card => card.Article, article)
            .Add(card => card.HeadingLevel, 3));

        cut.FindAll("a").Should().ContainSingle().Which.GetAttribute("href").Should().Be("/news/shield-win");
        cut.Find("h3").TextContent.Should().Be("Shield win");
        cut.Find(".news-card__backdrop").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find(".news-card__image").GetAttribute("src").Should().Be("/images/shield.jpg");
    }

    public async ValueTask DisposeAsync() => await _context.DisposeAsync();

    private sealed class NoGameProvider : ILiveScoreStatusProvider
    {
        public TimeSpan RefreshInterval => TimeSpan.FromHours(1);

        public TimeSpan ScoreboardRefreshInterval => TimeSpan.FromHours(1);

        public Task<LiveScoreSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(LiveScoreSnapshot.Unavailable(DateTimeOffset.UnixEpoch));
    }
}
