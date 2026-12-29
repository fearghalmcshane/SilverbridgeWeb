using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Drills.ChangeDrillStatus;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Drills;

internal sealed class ChangeDrillStatus : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // Which changes need coaching:manage depends on the drill, so the domain decides.
        app.MapPut("coaching/drills/{id:guid}/status", async (
            Guid id,
            ChangeStatusRequest request,
            ClaimsPrincipal claims,
            ISender sender) =>
        {
            Result result = await sender.Send(new ChangeDrillStatusCommand(
                id, request.Action, request.Note, request.Version, claims.ToCoachingActor()));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WriteLibrary)
        .WithTags(Tags.Coaching);
    }
}
