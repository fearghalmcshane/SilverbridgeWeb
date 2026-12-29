using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResourceFile;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Resources;

internal sealed class GetResourceFile : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("coaching/resources/{id:guid}/file", async (
            Guid id,
            ClaimsPrincipal claims,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<ResourceFileResponse> result = await sender.Send(
                new GetResourceFileQuery(id, claims.ToCoachingActor()), cancellationToken);

            return result.Match(file => Results.Stream(file.Content, file.ContentType, file.FileName), ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadLibrary)
        .WithTags(Tags.Coaching);
    }
}
