using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResources;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Resources;

internal sealed class GetResources : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("coaching/resources", async (
            [AsParameters] LibraryFilterRequest filter,
            ResourceCategory? category,
            ClaimsPrincipal claims,
            ISender sender) =>
        {
            Result<LibraryPage<ResourceSummaryResponse>> result = await sender.Send(
                new GetResourcesQuery(filter.ToFilter(), category, claims.ToCoachingActor()));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadLibrary)
        .WithTags(Tags.Coaching);
    }
}
