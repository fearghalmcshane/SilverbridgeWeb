using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts.EditPost;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class EditPost : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("social/posts/{id:guid}", async (Guid id, Request request, ISender sender) =>
        {
            Result result = await sender.Send(new EditPostCommand(id, request.Content, request.Version));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.WritePosts)
        .WithTags(Tags.Social);
    }

    internal sealed record Request(string Content, int Version);
}
