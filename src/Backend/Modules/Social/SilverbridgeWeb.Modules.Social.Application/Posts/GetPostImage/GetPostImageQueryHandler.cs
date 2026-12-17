using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostImage;

internal sealed class GetPostImageQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPostImageQuery, ReadOnlyMemory<byte>>
{
    public async Task<Result<ReadOnlyMemory<byte>>> Handle(GetPostImageQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql = "SELECT content FROM social.social_post_images WHERE request_id = @RequestId";

        byte[]? content = await connection.QuerySingleOrDefaultAsync<byte[]>(sql, request);

        return content is null
            ? Result.Failure<ReadOnlyMemory<byte>>(SocialPostErrors.NotFound(request.RequestId))
            : new ReadOnlyMemory<byte>(content);
    }
}
