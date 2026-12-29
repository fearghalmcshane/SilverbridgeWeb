using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Users.Application.Users.AssignRole;
using SilverbridgeWeb.Modules.Users.Domain.Users;

namespace SilverbridgeWeb.Modules.Users.Presentation.Users;

internal sealed class AddCoach : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // The role is fixed here, so users:coaches:manage can never be used to hand out any other role.
        app.MapPut("users/coaches/{userId:guid}", async (Guid userId, ISender sender) =>
        {
            Result result = await sender.Send(new AssignRoleCommand(userId, Role.Coach.Name));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ManageCoaches)
        .WithTags(Tags.Users);
    }
}
