using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace SilverbridgeWeb.WebUI.Services.ApiClients;

internal sealed class SocialApiClient(HttpClient httpClient) : IApiClient
{
    public string BaseEndpoint => "/social";

    public async Task<IReadOnlyList<SocialPostRequestResponse>?> GetRequestsAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<IReadOnlyList<SocialPostRequestResponse>>(
            $"{BaseEndpoint}/requests",
            cancellationToken);
    }

    /// <returns>The request, or <see langword="null"/> when it does not exist.</returns>
    public async Task<SocialPostRequestResponse?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.GetAsync($"{BaseEndpoint}/requests/{requestId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<SocialPostRequestResponse>(cancellationToken);
    }

    public async Task<byte[]> GetImageAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await httpClient.GetByteArrayAsync($"{BaseEndpoint}/requests/{requestId}/image", cancellationToken);
    }

    public async Task<Guid> CreateRequestAsync(
        SocialPostBrief brief,
        IReadOnlyCollection<SocialChannel> channels,
        byte[]? jpeg,
        string? imageAltText,
        CancellationToken cancellationToken = default)
    {
#pragma warning disable CA2000 // The form disposes the parts added to it.
        using MultipartFormDataContent form = [];
        form.Add(new StringContent(brief.Type.ToString()), "type");
        form.Add(new StringContent(brief.Points), "brief");

        if (brief.Tone is { } tone)
        {
            form.Add(new StringContent(tone.ToString()), "tone");
        }

        if (!string.IsNullOrWhiteSpace(brief.Link))
        {
            form.Add(new StringContent(brief.Link), "link");
        }

        if (brief.IncludeIrish)
        {
            form.Add(new StringContent("true"), "includeIrish");
        }

        foreach (SocialChannel channel in channels)
        {
            form.Add(new StringContent(channel.ToString()), "channels");
        }

        if (jpeg is not null)
        {
            ByteArrayContent image = new(jpeg);
            image.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(image, "image", "photo.jpg");
            form.Add(new StringContent(imageAltText ?? string.Empty), "imageAltText");
        }
#pragma warning restore CA2000

        using HttpResponseMessage response = await httpClient.PostAsync($"{BaseEndpoint}/requests", form, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<Guid>(cancellationToken);
    }

    public Task EditPostAsync(Guid postId, string content, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"{postId}", new { Content = content, Version = version }, cancellationToken);

    public Task RegenerateDraftAsync(Guid postId, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"{postId}/regenerate", new { Version = version }, cancellationToken);

    public Task ApprovePostAsync(Guid postId, int version, CancellationToken cancellationToken = default) =>
        PutAsync($"{postId}/approve", new { Version = version }, cancellationToken);

    public Task RejectPostAsync(Guid postId, CancellationToken cancellationToken = default) =>
        PutAsync<object?>($"{postId}/reject", null, cancellationToken);

    private async Task PutAsync<TRequest>(string path, TRequest request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await httpClient.PutAsJsonAsync(
            $"{BaseEndpoint}/posts/{path}",
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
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
        catch (System.Text.Json.JsonException)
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

internal enum SocialChannel
{
    Facebook = 0,
    Instagram = 1,
    WhatsApp = 2
}

internal enum SocialPostType
{
    News = 0,
    Greeting = 1,
    Congratulations = 2,
    Fixture = 3,
    TeamLineout = 4,
    Result = 5,
    Event = 6,
    Cancellation = 7,
    Bereavement = 8
}

internal enum SocialPostTone
{
    Happy = 0,
    Excited = 1,
    Neutral = 2,
    Sombre = 3
}

internal sealed record SocialPostBrief(SocialPostType Type, string Points, SocialPostTone? Tone, string? Link, bool IncludeIrish);

internal enum SocialPostStatus
{
    Drafting = 0,
    DraftFailed = 1,
    Drafted = 2,
    Approved = 3,
    Rejected = 4
}

internal sealed record SocialPostRequestResponse
{
    public required Guid Id { get; init; }
    public required SocialPostType Type { get; init; }
    public required string Brief { get; init; }
    public SocialPostTone? Tone { get; init; }
    public string? Link { get; init; }
    public bool IncludeIrish { get; init; }
    public required bool HasImage { get; init; }
    public string? ImageAltText { get; init; }
    public required string RequestedByName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public IReadOnlyList<SocialPostResponse> Posts { get; init; } = [];
}

internal sealed record SocialPostResponse
{
    public required Guid Id { get; init; }
    public required SocialChannel Channel { get; init; }
    public required SocialPostStatus Status { get; init; }
    public required string Content { get; init; }
    public required int Version { get; init; }
    public required int MaxLength { get; init; }
    public string? DraftError { get; init; }
    public string? ApprovedByName { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
}
