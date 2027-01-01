using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services.Coaching;

/// <summary>
/// Keeps what a coach is looking for while they open an item and come back, and remembers their team on this device.
/// </summary>
internal sealed class CoachingFilters(ProtectedLocalStorage storage)
{
    private const string StorageKey = "coaching-team";

    private bool _isLoaded;

    public LibraryQuery Drills { get; } = new();

    public LibraryQuery Sessions { get; } = new();

    public LibraryQuery Resources { get; } = new();

    private LibraryQuery[] All => [Drills, Sessions, Resources];

    /// <summary>Call after the first render: the browser's storage can't be read before then.</summary>
    /// <returns>Whether a remembered team was applied.</returns>
    public async Task<bool> LoadTeamAsync()
    {
        if (_isLoaded)
        {
            return false;
        }

        _isLoaded = true;

        try
        {
            ProtectedBrowserStorageResult<Team> result = await storage.GetAsync<Team>(StorageKey);
            if (result is not { Success: true, Value: { } team } || team == new Team(null, default, default))
            {
                return false;
            }

            foreach (LibraryQuery query in All)
            {
                (query.Age, query.Group, query.Code) = (team.Age, team.Group, team.Code);
            }

            return true;
        }
        catch (Exception exception) when (exception is JSException or CryptographicException or System.Text.Json.JsonException or OperationCanceledException)
        {
            // Storage is blocked, or was written with an old key. The coach just picks their team again.
            return false;
        }
    }

    /// <summary>Uses the team chosen on one page for the other pages too.</summary>
    public async Task SaveTeamAsync(LibraryQuery changed)
    {
        LibraryQuery[] others =
            [.. All.Where(query => (query.Age, query.Group, query.Code) != (changed.Age, changed.Group, changed.Code))];
        if (others.Length == 0)
        {
            return;
        }

        foreach (LibraryQuery other in others)
        {
            (other.Age, other.Group, other.Code) = (changed.Age, changed.Group, changed.Code);
            other.Page = 1;
        }

        try
        {
            await storage.SetAsync(StorageKey, new Team(changed.Age, changed.Group, changed.Code));
        }
        catch (Exception exception) when (exception is JSException or OperationCanceledException)
        {
            // Storage is blocked, so the choice lasts until the page is closed.
        }
    }

    internal sealed record Team(int? Age, PlayerGroup Group, GaelicCode Code);
}
