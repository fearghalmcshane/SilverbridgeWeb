using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Drills.EditDrill;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Drills;

internal sealed class EditDrill : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("coaching/drills/{id:guid}", async (Guid id, Request request, ClaimsPrincipal claims, ISender sender) =>
        {
            Result result = await sender.Send(
                new EditDrillCommand(id, request.Content, request.Version, claims.ToCoachingActor()));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WriteLibrary)
        .WithTags(Tags.Coaching);
    }

    internal sealed record Request(DrillContent Content, int Version);
}
