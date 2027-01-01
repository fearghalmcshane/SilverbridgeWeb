using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSession;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Sessions;

internal sealed class GetSession : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("coaching/sessions/{id:guid}", async (Guid id, ClaimsPrincipal claims, ISender sender) =>
        {
            Result<SessionResponse> result = await sender.Send(new GetSessionQuery(id, claims.ToCoachingActor()));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadLibrary)
        .WithTags(Tags.Coaching);
    }
}
