using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Infrastructure.Authentication;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.Social.Application.Posts.ApprovePost;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal sealed class ApprovePost : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("social/posts/{id:guid}/approve", async (Guid id, Request request, ClaimsPrincipal claims, ISender sender) =>
        {
            Result result = await sender.Send(
                new ApprovePostCommand(id, request.Version, claims.GetUserId(), claims.GetDisplayName()));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ApprovePosts)
        .WithTags(Tags.Social);
    }

    internal sealed record Request(int Version);
}
