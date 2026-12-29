using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Infrastructure.Authentication;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts.CreatePostRequest;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class CreatePostRequest : IEndpoint
{
    private const int MaxImageSizeInBytes = 5 * 1024 * 1024;

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("social/requests", async Task<IResult> (
            [FromForm] SocialPostType type,
            [FromForm] string brief,
            [FromForm] SocialPostTone? tone,
            [FromForm] string? link,
            [FromForm] bool? includeIrish,
            [FromForm] SocialChannel[] channels,
            [FromForm] string? imageAltText,
            IFormFile? image,
            ClaimsPrincipal claims,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            byte[]? jpeg = null;

            if (image is not null)
            {
                if (image.Length > MaxImageSizeInBytes)
                {
                    return ApiResults.Problem(Result.Failure(ImageTooLarge));
                }

                using var content = new MemoryStream();
                await image.CopyToAsync(content, cancellationToken);
                jpeg = content.ToArray();

                // The website converts photos before sending them. The bytes are checked, not the claimed type.
                if (!jpeg.AsSpan().StartsWith(JpegSignature))
                {
                    return ApiResults.Problem(Result.Failure(ImageNotJpeg));
                }
            }

            Result<Guid> result = await sender.Send(
                new CreatePostRequestCommand(
                    new SocialPostBrief(type, brief, tone, link, includeIrish ?? false),
                    channels,
                    jpeg is null ? (ReadOnlyMemory<byte>?)null : jpeg, // A null array would otherwise convert to an empty photo.
                    imageAltText,
                    claims.GetUserId(),
                    claims.GetDisplayName()),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WritePosts)
        .DisableAntiforgery()
        .WithTags(Tags.Social);
    }

    private static readonly Error ImageTooLarge = Error.Problem("SocialPosts.ImageTooLarge", "The photo is larger than 5 MB.");

    private static readonly Error ImageNotJpeg = Error.Problem("SocialPosts.ImageNotJpeg", "The photo must be a JPEG.");
}
