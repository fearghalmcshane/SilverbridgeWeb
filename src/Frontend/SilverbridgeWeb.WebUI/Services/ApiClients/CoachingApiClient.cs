using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace SilverbridgeWeb.WebUI.Services.ApiClients;

internal sealed class CoachingApiClient(HttpClient httpClient) : IApiClient
{
    public string BaseEndpoint => "/coaching";

    public Task<LibraryPage<DrillSummary>> GetDrillsAsync(LibraryQuery query, CancellationToken cancellationToken = default) =>
        GetAsync<LibraryPage<DrillSummary>>($"{BaseEndpoint}/drills{query.ToQueryString()}", cancellationToken)!;

    /// <returns>The drill, or <see langword="null"/> when it doesn't exist or isn't shared with this coach.</returns>
    public Task<DrillDetails?> GetDrillAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<DrillDetails>($"{BaseEndpoint}/drills/{id}", cancellationToken, isOptional: true);

    public async Task<Guid> CreateDrillAsync(DrillContent content, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PostAsJsonAsync($"{BaseEndpoint}/drills", content, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public async Task<Guid> DuplicateDrillAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PostAsync($"{BaseEndpoint}/drills/{id}/duplicate", null, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public Task EditDrillAsync(Guid id, DrillContent content, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"drills/{id}", new { Content = content, Version = version }, cancellationToken);

    public Task<LibraryPage<SessionSummary>> GetSessionsAsync(LibraryQuery query, CancellationToken cancellationToken = default) =>
        GetAsync<LibraryPage<SessionSummary>>($"{BaseEndpoint}/sessions{query.ToQueryString()}", cancellationToken)!;

    /// <returns>The session, or <see langword="null"/> when it doesn't exist or isn't shared with this coach.</returns>
    public Task<SessionDetails?> GetSessionAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<SessionDetails>($"{BaseEndpoint}/sessions/{id}", cancellationToken, isOptional: true);

    public async Task<Guid> CreateSessionAsync(SessionContent content, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PostAsJsonAsync($"{BaseEndpoint}/sessions", content, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public async Task<Guid> DuplicateSessionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PostAsync($"{BaseEndpoint}/sessions/{id}/duplicate", null, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public Task EditSessionAsync(Guid id, SessionContent content, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"sessions/{id}", new { Content = content, Version = version }, cancellationToken);

    public Task<LibraryPage<ResourceSummary>> GetResourcesAsync(LibraryQuery query, CancellationToken cancellationToken = default) =>
        GetAsync<LibraryPage<ResourceSummary>>($"{BaseEndpoint}/resources{query.ToQueryString()}", cancellationToken)!;

    /// <returns>The resource, or <see langword="null"/> when it doesn't exist or isn't shared with this coach.</returns>
    public Task<ResourceDetails?> GetResourceAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<ResourceDetails>($"{BaseEndpoint}/resources/{id}", cancellationToken, isOptional: true);

    public async Task<Guid> CreateResourceAsync(
        ResourceKind kind,
        ResourceContent content,
        Stream? file,
        string? fileName,
        CancellationToken cancellationToken = default)
    {
#pragma warning disable CA2000 // The form disposes the parts added to it.
        using MultipartFormDataContent form = [];
        Add("kind", kind.ToString());
        Add("title", content.Title);
        Add("summary", content.Summary);
        Add("category", content.Category.ToString());
        Add("code", content.Audience.Code.ToString());
        Add("group", content.Audience.Group.ToString());
        Add("minAge", content.Audience.MinAge.ToString(CultureInfo.InvariantCulture));
        Add("maxAge", content.Audience.MaxAge.ToString(CultureInfo.InvariantCulture));
        Add("link", content.Link);
        Add("body", content.Body);

        if (file is not null)
        {
            StreamContent part = new(file);
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(part, "file", fileName!);
        }

        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                form.Add(new StringContent(value), name);
            }
        }
#pragma warning restore CA2000

        using HttpResponseMessage response = await httpClient.PostAsync($"{BaseEndpoint}/resources", form, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public Task EditResourceAsync(Guid id, ResourceContent content, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"resources/{id}", new { Content = content, Version = version }, cancellationToken);

    /// <summary>The response's headers, with its content still to be read. The caller disposes it.</summary>
    public Task<HttpResponseMessage> GetFileAsync(Guid resourceId, CancellationToken cancellationToken) =>
        httpClient.GetAsync($"{BaseEndpoint}/resources/{resourceId}/file", HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    public Task ChangeStatusAsync(
        LibraryItemType type,
        Guid id,
        PublicationAction action,
        string? note,
        int version,
        CancellationToken cancellationToken = default) =>
        PutAsync($"{PathFor(type)}/{id}/status", new { Action = action, Note = note, Version = version }, cancellationToken);

    public async Task DeleteAsync(LibraryItemType type, Guid id, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.DeleteAsync($"{BaseEndpoint}/{PathFor(type)}/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static string PathFor(LibraryItemType type) => type switch
    {
        LibraryItemType.Drill => "drills",
        LibraryItemType.Session => "sessions",
        _ => "resources"
    };

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken, bool isOptional = false)
        where T : class
    {
        using HttpResponseMessage response = await httpClient.GetAsync(path, cancellationToken);
        if (isOptional && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }

    private async Task PutAsync<TRequest>(string path, TRequest request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await httpClient.PutAsJsonAsync($"{BaseEndpoint}/{path}", request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<Guid>(cancellationToken);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ProblemDetails? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        }
        catch (JsonException)
        {
            // Not a problem response; fall back to the status code below.
        }

        string status = ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
        throw new HttpRequestException(
            problem?.Detail ?? problem?.Title ?? $"Request failed with status code {status}.",
            null,
            response.StatusCode);
    }
}

#pragma warning disable CA1515, CA1054, CA1056 // Component parameters must be public, so the types they carry are too.
public enum LibraryItemType
{
    Drill = 0,
    Resource = 1,
    Session = 2
}

public enum LibraryView
{
    Library = 0,
    Mine = 1,
    Review = 2,
    Archived = 3
}

public enum PublicationStatus
{
    Draft = 0,
    Submitted = 1,
    Published = 2,
    Archived = 3
}

public enum PublicationAction
{
    Submit = 0,
    Withdraw = 1,
    Publish = 2,
    Return = 3,
    Archive = 4,
    Restore = 5
}

public enum GaelicCode
{
    Any = 0,
    Football = 1,
    Hurling = 2
}

public enum PlayerGroup
{
    Everyone = 0,
    BoysAndMen = 1,
    GirlsAndWomen = 2
}

public enum DrillSection
{
    WarmUp = 0,
    Skills = 1,
    SmallSidedGame = 2,
    FullGame = 3,
    Conditioning = 4,
    CoolDown = 5
}

public enum DrillSetting
{
    Pitch = 0,
    Gym = 1,
    Indoor = 2
}

[Flags]
public enum DrillFocus
{
    None = 0,
    Speed = 1,
    Agility = 1 << 1,
    Strength = 1 << 2,
    Stamina = 1 << 3,
    Passing = 1 << 4,
    Catching = 1 << 5,
    Carrying = 1 << 6,
    Tackling = 1 << 7,
    Shooting = 1 << 8,
    Attacking = 1 << 9,
    Defending = 1 << 10,
    Restarts = 1 << 11,
    DecisionMaking = 1 << 12
}

public enum ResourceKind
{
    Guide = 0,
    Link = 1,
    File = 2
}

public enum ResourceCategory
{
    Coaching = 0,
    Nutrition = 1,
    PlayerDevelopment = 2,
    Statistics = 3,
    StrengthAndConditioning = 4,
    InjuryPrevention = 5,
    Safeguarding = 6,
    RulesAndRefereeing = 7,
    Other = 8
}

/// <summary>What a coach is looking for. Each library page keeps one.</summary>
public sealed class LibraryQuery
{
    public const int PageSize = 24;

    public LibraryView View { get; set; }

    public string? Search { get; set; }

    public int? Age { get; set; }

    public PlayerGroup Group { get; set; }

    public GaelicCode Code { get; set; }

    public DrillSection? Section { get; set; }

    public DrillSetting? Setting { get; set; }

    public DrillFocus? Focus { get; set; }

    public ResourceCategory? Category { get; set; }

    public int Page { get; set; } = 1;

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search) || Age is not null || Group != PlayerGroup.Everyone || Code != GaelicCode.Any ||
        Section is not null || Setting is not null || Focus is not null || Category is not null;

    public void ClearFilters()
    {
        Search = null;
        Age = null;
        Group = PlayerGroup.Everyone;
        Code = GaelicCode.Any;
        Section = null;
        Setting = null;
        Focus = null;
        Category = null;
        Page = 1;
    }

    public string ToQueryString()
    {
        StringBuilder query = new($"?view={View}&page={Page.ToString(CultureInfo.InvariantCulture)}&pageSize={PageSize}");
        Add("search", string.IsNullOrWhiteSpace(Search) ? null : Search.Trim());
        Add("age", Age?.ToString(CultureInfo.InvariantCulture));
        Add("group", Group == PlayerGroup.Everyone ? null : Group.ToString());
        Add("code", Code == GaelicCode.Any ? null : Code.ToString());
        Add("section", Section?.ToString());
        Add("setting", Setting?.ToString());
        Add("focus", Focus?.ToString());
        Add("category", Category?.ToString());
        return query.ToString();

        void Add(string name, string? value)
        {
            if (value is not null)
            {
                query.Append('&').Append(name).Append('=').Append(Uri.EscapeDataString(value));
            }
        }
    }
}

public sealed record LibraryPage<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize, int AwaitingReview);

/// <remarks>Settable, because the forms bind to it.</remarks>
public sealed record Audience
{
    public const int YoungestAge = 4;

    /// <summary>Stands for every adult team.</summary>
    public const int AdultAge = 21;

    public GaelicCode Code { get; set; } = GaelicCode.Football;

    public PlayerGroup Group { get; set; }

    public int MinAge { get; set; } = 10;

    public int MaxAge { get; set; } = AdultAge;
}

public sealed record Publication(
    PublicationStatus Status,
    string AuthorName,
    string? ReviewNote,
    int Version,
    DateTime UpdatedAtUtc,
    bool CanEdit,
    bool CanDelete,
    IReadOnlyList<PublicationAction> Actions);

/// <remarks>Settable, because the form binds to it.</remarks>
public sealed record DrillContent
{
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DrillSection Section { get; set; } = DrillSection.Skills;
    public DrillSetting Setting { get; set; }
    public DrillFocus Focus { get; set; }
    public Audience Audience { get; set; } = new();
    public int DurationMinutes { get; set; } = 10;
    public int MinPlayers { get; set; } = 6;
    public int? MaxPlayers { get; set; }
    public string? Equipment { get; set; }
    public string? Setup { get; set; }
    public string? CoachingPoints { get; set; }
    public string? Easier { get; set; }
    public string? Harder { get; set; }

    /// <summary>Only drillBoard.js reads the drawing, so it passes through here as it is.</summary>
    public JsonElement? Diagram { get; set; }
}

public sealed record DrillDetails(Guid Id, DrillContent Content, Publication Publication);

public sealed record DrillSummary
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public DrillSection Section { get; init; }
    public DrillFocus Focus { get; init; }
    public GaelicCode Code { get; init; }
    public PlayerGroup Group { get; init; }
    public int MinAge { get; init; }
    public int MaxAge { get; init; }
    public int DurationMinutes { get; init; }
    public int MinPlayers { get; init; }
    public int? MaxPlayers { get; init; }
    public PublicationStatus Status { get; init; }
    public required string AuthorName { get; init; }
    public JsonElement? Diagram { get; init; }
}

/// <remarks>Settable, because the form binds to it.</remarks>
public sealed class SessionContent
{
    public const int MaxItems = 40;

    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public Audience Audience { get; set; } = new();

    /// <summary>In the order they happen.</summary>
    public IList<SessionItem> Items { get; init; } = [];
}

/// <remarks>A class, not a record: two water breaks are two different parts of a session.</remarks>
public sealed class SessionItem
{
    public DrillSection Section { get; set; }

    /// <summary><see langword="null"/> for an activity that isn't a drill.</summary>
    public Guid? DrillId { get; init; }

    public string? Title { get; set; }
    public int Minutes { get; set; }
    public string? Note { get; set; }
}

/// <param name="Drills">As they are now, without any that were deleted or taken out of the library.</param>
public sealed record SessionDetails(Guid Id, SessionContent Content, IReadOnlyList<SessionDrill> Drills, Publication Publication);

public sealed record SessionDrill(Guid Id, DrillContent Content, PublicationStatus Status);

public sealed record SessionSummary
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public int MinAge { get; init; }
    public int MaxAge { get; init; }
    public GaelicCode Code { get; init; }
    public PlayerGroup Group { get; init; }
    public int DurationMinutes { get; init; }
    public int DrillCount { get; init; }
    public PublicationStatus Status { get; init; }
    public required string AuthorName { get; init; }
}

/// <remarks>Settable, because the form binds to it.</remarks>
public sealed record ResourceContent
{
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public ResourceCategory Category { get; set; }
    public Audience Audience { get; set; } = new() { Code = GaelicCode.Any, MinAge = Audience.YoungestAge };
    public string? Link { get; set; }
    public string? Body { get; set; }
}

public sealed record ResourceDetails(
    Guid Id,
    ResourceKind Kind,
    ResourceContent Content,
    string? FileName,
    long? FileSizeInBytes,
    Publication Publication);

public sealed record ResourceSummary
{
    public required Guid Id { get; init; }
    public ResourceKind Kind { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public ResourceCategory Category { get; init; }
    public GaelicCode Code { get; init; }
    public PlayerGroup Group { get; init; }
    public int MinAge { get; init; }
    public int MaxAge { get; init; }
    public PublicationStatus Status { get; init; }
    public required string AuthorName { get; init; }
}
#pragma warning restore CA1515, CA1054, CA1056
