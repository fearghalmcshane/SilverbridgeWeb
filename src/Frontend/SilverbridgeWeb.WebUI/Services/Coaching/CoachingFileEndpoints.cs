using System.Net.Http.Headers;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services.Coaching;

internal static class CoachingFileEndpoints
{
    public static string UrlFor(Guid resourceId) => $"/coaching/files/{resourceId}";

    /// <summary>
    /// The files are private and so is the API, so this passes a file on with the coach's own access. The API decides
    /// whether they may have it.
    /// </summary>
    public static IEndpointRouteBuilder MapCoachingFileEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/coaching/files/{id:guid}", GetFileAsync).RequireAuthorization();

        return app;
    }

    private static async Task GetFileAsync(Guid id, HttpContext context, CoachingApiClient client, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetFileAsync(id, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            context.Response.StatusCode = (int)response.StatusCode;
            return;
        }

        HttpContentHeaders headers = response.Content.Headers;
        string contentType = headers.ContentType?.ToString() ?? "application/octet-stream";
        bool opensInBrowser = contentType is "application/pdf" or "image/jpeg" or "image/png" or "image/webp";

        Microsoft.Net.Http.Headers.ContentDispositionHeaderValue disposition = new(opensInBrowser ? "inline" : "attachment");
        disposition.SetHttpFileName(headers.ContentDisposition?.FileNameStar ?? headers.ContentDisposition?.FileName?.Trim('"') ?? "file");

        context.Response.ContentType = contentType;
        context.Response.ContentLength = headers.ContentLength;
        context.Response.Headers.ContentDisposition = disposition.ToString();
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.CacheControl = "private, no-store";

        await response.Content.CopyToAsync(context.Response.Body, cancellationToken);
    }
}
