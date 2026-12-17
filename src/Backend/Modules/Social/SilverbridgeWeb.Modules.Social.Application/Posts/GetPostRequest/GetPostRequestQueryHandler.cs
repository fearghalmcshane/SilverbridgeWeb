using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostRequest;

internal sealed class GetPostRequestQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPostRequestQuery, SocialPostRequestResponse>
{
    public async Task<Result<SocialPostRequestResponse>> Handle(
        GetPostRequestQuery request,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            $"""
             SELECT {SocialPostRequestResponse.Columns}
             FROM social.social_post_requests r
             WHERE r.id = @RequestId;

             SELECT {SocialPostResponse.Columns}
             FROM social.social_posts
             WHERE request_id = @RequestId
             ORDER BY channel;
             """;

        await using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(sql, request);

        SocialPostRequestResponse? response = await reader.ReadSingleOrDefaultAsync<SocialPostRequestResponse>();
        if (response is null)
        {
            return Result.Failure<SocialPostRequestResponse>(SocialPostErrors.NotFound(request.RequestId));
        }

        return response with { Posts = [.. await reader.ReadAsync<SocialPostResponse>()] };
    }
}
