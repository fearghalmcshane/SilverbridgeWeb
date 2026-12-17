using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts;
using SilverbridgeWeb.Modules.Social.Application.Posts.GetPostRequests;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class GetPostRequests : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("social/requests", async (ISender sender) =>
        {
            Result<IReadOnlyCollection<SocialPostRequestResponse>> result = await sender.Send(new GetPostRequestsQuery());

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadPosts)
        .WithTags(Tags.Social);
    }
}
