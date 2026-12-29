using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Resources.CreateResource;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Resources;

internal sealed class CreateResource : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // A form rather than JSON, because a resource can be a file. The handler checks the file's size and type.
        app.MapPost("coaching/resources", async (
            [FromForm] Request request,
            IFormFile? file,
            ClaimsPrincipal claims,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            await using Stream? content = file?.OpenReadStream();

            Result<Guid> result = await sender.Send(
                new CreateResourceCommand(
                    request.Kind,
                    new ResourceContent(
                        request.Title ?? string.Empty,
                        request.Summary ?? string.Empty,
                        request.Category,
                        new Audience(request.Code, request.Group, request.MinAge, request.MaxAge),
                        request.Link,
                        request.Body),
                    content is null ? null : new ResourceUpload(content, file!.FileName, file.Length),
                    claims.ToCoachingActor()),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WriteLibrary)
        .DisableAntiforgery()
        .WithTags(Tags.Coaching);
    }

    internal sealed class Request
    {
        public ResourceKind Kind { get; init; }

        public string? Title { get; init; }

        public string? Summary { get; init; }

        public ResourceCategory Category { get; init; }

        public GaelicCode Code { get; init; }

        public PlayerGroup Group { get; init; }

        public int MinAge { get; init; }

        public int MaxAge { get; init; }

        public string? Link { get; init; }

        public string? Body { get; init; }
    }
}
