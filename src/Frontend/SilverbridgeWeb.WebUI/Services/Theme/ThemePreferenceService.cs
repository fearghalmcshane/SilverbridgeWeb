using Microsoft.JSInterop;

namespace SilverbridgeWeb.WebUI.Services.Theme;

internal sealed class ThemePreferenceService(
    IJSRuntime jsRuntime,
    ILogger<ThemePreferenceService> logger) : IAsyncDisposable
{
    private const string ModulePath = "./js/themePreference.js";
    private readonly IJSRuntime _jsRuntime = jsRuntime;
    private IJSObjectReference? _module;
    private DotNetObjectReference<ThemePreferenceService>? _objectReference;
    private bool _systemIsDark;

    internal event EventHandler<SystemThemeChangedEventArgs>? SystemThemeChanged;

    internal async Task<ThemePreferenceState> InitializeAsync()
    {
        _objectReference ??= DotNetObjectReference.Create(this);

        try
        {
            _module ??= await _jsRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath);
            ThemePreferenceResult result = await _module.InvokeAsync<ThemePreferenceResult>(
                "initialize",
                _objectReference);

            _systemIsDark = result.SystemIsDark;
            return ThemePreferenceResolver.Resolve(result.Preference, _systemIsDark);
        }
        catch (Exception ex) when (IsJSInteropFailure(ex))
        {
            logger.LogWarning(ex, "Unable to initialize the theme preference using JavaScript");
            return ThemePreferenceResolver.Resolve(preference: null, _systemIsDark);
        }
    }

    internal async Task<bool> SetPreferenceAsync(ThemePreference preference)
    {
        try
        {
            _module ??= await _jsRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath);
            return await _module.InvokeAsync<bool>("setPreference", preference.ToString());
        }
        catch (Exception ex) when (IsJSInteropFailure(ex))
        {
            logger.LogWarning(ex, "Unable to apply or persist the theme preference using JavaScript");
            return ThemePreferenceResolver.Resolve(preference.ToString(), _systemIsDark).IsDarkMode;
        }
    }

    [JSInvokable]
    public Task OnSystemThemeChanged(bool isDarkMode)
    {
        _systemIsDark = isDarkMode;
        SystemThemeChanged?.Invoke(this, new(isDarkMode));
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("dispose");
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                _module = null;
            }
        }

        _objectReference?.Dispose();
        GC.SuppressFinalize(this);
    }

    private static bool IsJSInteropFailure(Exception exception) =>
        exception is JSException or JSDisconnectedException or OperationCanceledException;

    private sealed record ThemePreferenceResult(string Preference, bool SystemIsDark);
}
