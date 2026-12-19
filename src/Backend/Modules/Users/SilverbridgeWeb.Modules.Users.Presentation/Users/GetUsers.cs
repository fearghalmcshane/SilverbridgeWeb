using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Users.Application.Users.GetUsers;

namespace SilverbridgeWeb.Modules.Users.Presentation.Users;

internal sealed class GetUsers : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // Every member holds users:read for their own profile, so listing everyone needs the role permission.
        app.MapGet("users", async (ISender sender, string? search, int page = 1, int pageSize = 25) =>
        {
            Result<PagedUsersResponse> result = await sender.Send(new GetUsersQuery(search, page, pageSize));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ModifyRoles)
        .WithTags(Tags.Users);
    }
}
