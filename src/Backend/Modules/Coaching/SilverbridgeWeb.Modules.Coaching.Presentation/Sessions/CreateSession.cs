using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Coaching.Application.Sessions.CreateSession;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Presentation.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Sessions;

internal sealed class CreateSession : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("coaching/sessions", async (SessionContent content, ClaimsPrincipal claims, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new CreateSessionCommand(content, claims.ToCoachingActor()));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WriteLibrary)
        .WithTags(Tags.Coaching);
    }
}
