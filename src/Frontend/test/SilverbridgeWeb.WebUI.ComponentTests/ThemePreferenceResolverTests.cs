using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SilverbridgeWeb.WebUI.Services.Theme;
using System.Text.Json;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class ThemePreferenceResolverTests
{
    [Theory]
    [InlineData("Dark", false, "Dark", true)]
    [InlineData("Light", true, "Light", false)]
    [InlineData("System", true, "System", true)]
    [InlineData("system", false, "System", false)]
    [InlineData(null, true, "System", true)]
    [InlineData("unsupported", false, "System", false)]
    [InlineData("99", true, "System", true)]
    public void ResolvesPreferenceAndEffectiveTheme(
        string? storedPreference,
        bool systemIsDark,
        string expectedPreference,
        bool expectedIsDarkMode)
    {
        ThemePreferenceState result = ThemePreferenceResolver.Resolve(storedPreference, systemIsDark);

        result.Preference.ToString().Should().Be(expectedPreference);
        result.IsDarkMode.Should().Be(expectedIsDarkMode);
    }

    [Fact]
    public async Task SystemFallbackUsesSystemThemeRatherThanStoredOverride()
    {
        await using ThemeRuntime runtime = new();
        await using ThemePreferenceService service = new(runtime, NullLogger<ThemePreferenceService>.Instance);

        ThemePreferenceState initial = await service.InitializeAsync();
        bool fallback = await service.SetPreferenceAsync(ThemePreference.System);

        initial.Preference.Should().Be(ThemePreference.Dark);
        initial.IsDarkMode.Should().BeTrue();
        fallback.Should().BeFalse();
    }

    private sealed class ThemeRuntime : IJSRuntime, IJSObjectReference
    {
#pragma warning disable BL0016 // This test double does not invoke JavaScript.
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            Dispatch<TValue>(identifier);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Dispatch<TValue>(identifier);
#pragma warning restore BL0016

        private ValueTask<TValue> Dispatch<TValue>(string identifier) =>
            identifier switch
            {
                "import" => ValueTask.FromResult((TValue)(object)this),
                "initialize" => ValueTask.FromResult(JsonSerializer.Deserialize<TValue>(
                    """{"preference":"Dark","systemIsDark":false}""",
                    JsonSerializerOptions.Web)!),
                "setPreference" => ValueTask.FromException<TValue>(new JSException("Interop failed")),
                _ => ValueTask.FromResult(default(TValue)!)
            };

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
