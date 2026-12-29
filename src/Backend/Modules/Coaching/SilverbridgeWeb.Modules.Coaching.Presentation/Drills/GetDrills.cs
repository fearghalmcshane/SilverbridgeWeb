using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrills;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Drills;

internal sealed class GetDrills : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("coaching/drills", async (
            [AsParameters] LibraryFilterRequest filter,
            DrillSection? section,
            DrillSetting? setting,
            DrillFocus? focus,
            ClaimsPrincipal claims,
            ISender sender) =>
        {
            Result<LibraryPage<DrillSummaryResponse>> result = await sender.Send(
                new GetDrillsQuery(filter.ToFilter(), section, setting, focus, claims.ToCoachingActor()));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadLibrary)
        .WithTags(Tags.Coaching);
    }
}
