using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts.GetPostImage;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class GetPostImage : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("social/requests/{id:guid}/image", async (Guid id, ISender sender) =>
        {
            Result<ReadOnlyMemory<byte>> result = await sender.Send(new GetPostImageQuery(id));

            return result.Match(content => Results.Bytes(content, "image/jpeg"), ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ReadPosts)
        .WithTags(Tags.Social);
    }
}
