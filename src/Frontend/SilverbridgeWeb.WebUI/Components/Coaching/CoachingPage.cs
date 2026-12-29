using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Polly.Timeout;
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
    private Guid? _loadedId;
    private bool _hasLoaded;
    private bool _isReloading;

    [Inject]
    internal CoachingApiClient CoachingApiClient { get; set; } = null!;

    [Inject]
    internal UsersApiClient UsersApiClient { get; set; } = null!;

    protected CoachingPageState State { get; private set; }

    /// <summary>Whether this is the Coaching Officer or an administrator.</summary>
    protected bool CanManage { get; private set; }

    protected virtual string RequiredPermission => AppPermissions.ReadCoachingLibrary;

    /// <summary>
    /// The item in the page's address, if it has one. Blazor keeps the same page when only this changes, so the page
    /// loads again.
    /// </summary>
    protected virtual Guid? RouteId => null;

    /// <summary>Must also clear what is left from another item.</summary>
    /// <returns><see langword="false"/> when what the page is about doesn't exist.</returns>
    protected abstract Task<bool> LoadAsync();

    protected override Task OnParametersSetAsync() =>
        _hasLoaded && _loadedId == RouteId ? Task.CompletedTask : ReloadAsync();

    protected async Task ReloadAsync()
    {
        // The load that is running notices a new address itself.
        if (_isReloading)
        {
            return;
        }

        _isReloading = true;
        _hasLoaded = true;
        State = CoachingPageState.Loading;

        try
        {
            CoachingPageState state;
            do
            {
                _loadedId = RouteId;
                state = await LoadStateAsync();
            }
            while (_loadedId != RouteId);

            State = state;
        }
        finally
        {
            _isReloading = false;
        }
    }

    private async Task<CoachingPageState> LoadStateAsync()
    {
        try
        {
            UserPermissionsResponse? permissions = await UsersApiClient.GetPermissionsAsync();
            CanManage = permissions?.Permissions.Contains(AppPermissions.ManageCoachingLibrary) ?? false;

            if (permissions?.Permissions.Contains(RequiredPermission) != true)
            {
                return CoachingPageState.Denied;
            }

            return await LoadAsync() ? CoachingPageState.Ready : CoachingPageState.NotFound;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            return exception is HttpRequestException { StatusCode: HttpStatusCode.Forbidden }
                ? CoachingPageState.Denied
                : CoachingPageState.Failed;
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

    /// <summary>
    /// Whether a call to the API failed or took too long. A timeout is an <see cref="OperationCanceledException"/> from the
    /// client itself, or a <see cref="TimeoutRejectedException"/> from the clients that retry.
    /// </summary>
    internal static bool IsApiFailure(Exception exception) =>
        exception is HttpRequestException or OperationCanceledException or TimeoutRejectedException;

    /// <summary>What the API said was wrong, or a general message when it couldn't be reached, broke or took too long.</summary>
    internal static string DescribeError(Exception exception) => exception switch
    {
        HttpRequestException { StatusCode: < HttpStatusCode.InternalServerError } => exception.Message,
        HttpRequestException => "That didn't work. Please try again shortly.",
        _ => "That took too long, so it may or may not have been saved. Check the library before you try again."
    };
}
