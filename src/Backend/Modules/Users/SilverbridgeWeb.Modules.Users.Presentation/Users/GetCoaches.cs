using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Users.Application.Users.GetCoaches;

namespace SilverbridgeWeb.Modules.Users.Presentation.Users;

internal sealed class GetCoaches : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("users/coaches", async (string? search, ISender sender) =>
        {
            Result<IReadOnlyCollection<CoachResponse>> result = await sender.Send(new GetCoachesQuery(search));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ManageCoaches)
        .WithTags(Tags.Users);
    }
}
