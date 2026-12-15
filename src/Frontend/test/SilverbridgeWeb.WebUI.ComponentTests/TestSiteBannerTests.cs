using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Components.Shared;
using SilverbridgeWeb.WebUI.Services.Site;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class TestSiteBannerTests : IDisposable
{
    private readonly BunitContext _context = new();

    public TestSiteBannerTests()
    {
        _context.Services.AddMudServices();
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void ShowsNoticeOnTestSite()
    {
        _context.Services.AddSingleton(Options.Create(new SiteOptions { IsTestSite = true }));

        IRenderedComponent<TestSiteBanner> cut = _context.Render<TestSiteBanner>();

        AngleSharp.Dom.IElement banner = cut.Find(".test-site-banner");
        banner.GetAttribute("role").Should().Be("note");
        banner.TextContent.Should().Contain("Test site.");
        cut.Find("a").GetAttribute("href").Should().Be("https://silverbridgeharps.club");
    }

    [Fact]
    public void RendersNothingOnPublicSite()
    {
        _context.Services.AddSingleton(Options.Create(new SiteOptions { IsTestSite = false }));

        IRenderedComponent<TestSiteBanner> cut = _context.Render<TestSiteBanner>();

        cut.Markup.Trim().Should().BeEmpty();
    }

    public void Dispose() => _context.Dispose();
}
