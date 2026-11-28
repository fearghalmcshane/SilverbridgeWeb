using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using Xunit;

namespace SilverbridgeWeb.WebUI.BrowserTests;

[Collection(HarnessCollection.Name)]
public sealed class ShellBrowserTests(HarnessFixture harness) : PageTest
{
    [Fact]
    public async Task AppliesSystemDarkThemeAndRendersShell()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });

        await Page.GotoAsync(harness.Address);

        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("system");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme"))
            .Should().Be("dark");
        await Expect(Page.GetByRole(AriaRole.Banner)).ToContainTextAsync("Silverbridge Harps");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Club dashboard" })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Navigation, new() { Name = "Primary navigation" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PersistsManualThemeOverrideAfterReload()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await Page.GotoAsync(harness.Address);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Light mode" }).ClickAsync();

        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("light");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme"))
            .Should().Be("light");

        await Page.ReloadAsync();

        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("light");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme"))
            .Should().Be("light");
    }

    [Fact]
    public async Task ReportsSystemThemeSeparatelyFromStoredOverride()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await Page.AddInitScriptAsync("localStorage.setItem('silverbridge-theme-preference', 'Dark')");

        await Page.GotoAsync(harness.Address);

        (await Page.EvaluateAsync<bool>("window.themeInitialization.systemIsDark")).Should().BeFalse();
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme")).Should().Be("dark");
    }

    [Fact]
    public async Task AppliesSessionPreferenceWhenStorageIsUnavailable()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await Page.AddInitScriptAsync("""
            for (const method of ["getItem", "setItem", "removeItem"]) {
                Storage.prototype[method] = () => { throw new DOMException("Storage unavailable", "SecurityError"); };
            }
            """);

        await Page.GotoAsync(harness.Address);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Light mode" }).ClickAsync();
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });

        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("light");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme")).Should().Be("light");

        await Page.GetByRole(AriaRole.Button, new() { Name = "System mode" }).ClickAsync();
        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("system");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme")).Should().Be("dark");

        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("data-theme-preference", "system");
        await Expect(Page.Locator("html")).ToHaveCSSAsync("color-scheme", "light");
    }

    [Fact]
    public async Task SwitchingToSystemUsesOsThemeWhenRemovingStoredOverrideFails()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await Page.AddInitScriptAsync("""
            localStorage.setItem("silverbridge-theme-preference", "Dark");
            Storage.prototype.removeItem = () => { throw new DOMException("Storage unavailable", "SecurityError"); };
            """);

        await Page.GotoAsync(harness.Address);
        await Page.GetByRole(AriaRole.Button, new() { Name = "System mode" }).ClickAsync();

        (await Page.Locator("html").GetAttributeAsync("data-theme-preference")).Should().Be("system");
        (await Page.Locator("html").EvaluateAsync<string>("element => element.style.colorScheme")).Should().Be("light");
    }

    [Fact]
    public async Task KeyboardSkipLinkMovesFocusToMainContent()
    {
        await Page.GotoAsync(harness.Address);

        await Page.Keyboard.PressAsync("Tab");
        (await Page.EvaluateAsync<string>("document.activeElement.className")).Should().Be("skip-link");

        await Page.Keyboard.PressAsync("Enter");

        (await Page.EvaluateAsync<string>("document.activeElement.id")).Should().Be("main-content");
    }

    [Fact]
    public async Task MobileViewportHasNoHorizontalOverflow()
    {
        await Page.SetViewportSizeAsync(375, 812);
        await Page.GotoAsync(harness.Address);

        bool hasNoOverflow = await Page.EvaluateAsync<bool>(
            "document.documentElement.scrollWidth <= document.documentElement.clientWidth");

        hasNoOverflow.Should().BeTrue();
    }
}
