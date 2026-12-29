using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Drills.DeleteDrill;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Drills;

internal sealed class DeleteDrill : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("coaching/drills/{id:guid}", async (Guid id, ClaimsPrincipal claims, ISender sender) =>
        {
            Result result = await sender.Send(new DeleteDrillCommand(id, claims.ToCoachingActor()));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WriteLibrary)
        .WithTags(Tags.Coaching);
    }
}
