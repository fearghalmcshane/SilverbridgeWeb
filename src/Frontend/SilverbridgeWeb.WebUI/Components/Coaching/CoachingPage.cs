using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.Authorization;

namespace SilverbridgeWeb.WebUI.Components.Coaching;

#pragma warning disable CA1515 // Component parameters must be public, so the types they carry are too.
public enum CoachingPageState
{
    Loading = 0,
    Ready = 1,
    Denied = 2,
    NotFound = 3,
    Failed = 4
}

/// <summary>
/// Checks access and loads a coaching page's data. The page shows its content inside <see cref="CoachingState"/>. This only
/// decides what to show: the API checks every request itself.
/// </summary>
public abstract class CoachingPage : ComponentBase
#pragma warning restore CA1515
{
    [Inject]
    internal CoachingApiClient CoachingApiClient { get; set; } = null!;

    [Inject]
    internal UsersApiClient UsersApiClient { get; set; } = null!;

    protected CoachingPageState State { get; private set; }

    /// <summary>Whether this is the Coaching Officer or an administrator.</summary>
    protected bool CanManage { get; private set; }

    protected virtual string RequiredPermission => AppPermissions.ReadCoachingLibrary;

    /// <returns><see langword="false"/> when what the page is about doesn't exist.</returns>
    protected abstract Task<bool> LoadAsync();

    protected override Task OnInitializedAsync() => ReloadAsync();

    protected async Task ReloadAsync()
    {
        State = CoachingPageState.Loading;

        try
        {
            UserPermissionsResponse? permissions = await UsersApiClient.GetPermissionsAsync();
            CanManage = permissions?.Permissions.Contains(AppPermissions.ManageCoachingLibrary) ?? false;

            if (permissions?.Permissions.Contains(RequiredPermission) != true)
            {
                State = CoachingPageState.Denied;
                return;
            }

            State = await LoadAsync() ? CoachingPageState.Ready : CoachingPageState.NotFound;
        }
        catch (HttpRequestException exception)
        {
            State = exception.StatusCode is HttpStatusCode.Forbidden ? CoachingPageState.Denied : CoachingPageState.Failed;
        }
    }

    /// <summary>Asks before a form's unsaved changes are lost.</summary>
    protected static async Task ConfirmLeavingAsync(IJSRuntime jsRuntime, LocationChangingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            if (!await jsRuntime.InvokeAsync<bool>("confirm", "Leave without saving your changes?"))
            {
                context.PreventNavigation();
            }
        }
        catch (JSDisconnectedException)
        {
            // The page has gone, so there is nobody to ask.
        }
    }

    /// <summary>What the API said was wrong, or a general message when it couldn't be reached or broke.</summary>
    internal static string DescribeError(HttpRequestException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.StatusCode is null or >= HttpStatusCode.InternalServerError
            ? "That didn't work. Nothing was changed. Please try again shortly."
            : exception.Message;
    }
}
