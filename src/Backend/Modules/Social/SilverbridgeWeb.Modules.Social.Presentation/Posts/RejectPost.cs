using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts.RejectPost;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class RejectPost : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("social/posts/{id:guid}/reject", async (Guid id, ISender sender) =>
        {
            Result result = await sender.Send(new RejectPostCommand(id));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ApprovePosts)
        .WithTags(Tags.Social);
    }
}
