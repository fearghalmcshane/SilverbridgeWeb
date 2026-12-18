using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostRequests;

internal sealed class GetPostRequestsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPostRequestsQuery, IReadOnlyCollection<SocialPostRequestResponse>>
{
    private const int MaxRequests = 100;

    public async Task<Result<IReadOnlyCollection<SocialPostRequestResponse>>> Handle(
        GetPostRequestsQuery request,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string requestsSql =
            $"""
             SELECT {SocialPostRequestResponse.Columns}
             FROM social.social_post_requests r
             ORDER BY r.created_at_utc DESC
             LIMIT @MaxRequests
             """;

        List<SocialPostRequestResponse> requests =
            (await connection.QueryAsync<SocialPostRequestResponse>(requestsSql, new { MaxRequests })).AsList();

        const string postsSql =
            $"""
             SELECT {SocialPostResponse.Columns}
             FROM social.social_posts
             WHERE request_id = ANY(@Ids)
             ORDER BY channel
             """;

        Guid[] ids = [.. requests.Select(r => r.Id)];
        ILookup<Guid, SocialPostResponse> posts =
            (await connection.QueryAsync<SocialPostResponse>(postsSql, new { Ids = ids })).ToLookup(p => p.RequestId);

        return requests.ConvertAll(r => r with { Posts = [.. posts[r.Id]] });
    }
}
