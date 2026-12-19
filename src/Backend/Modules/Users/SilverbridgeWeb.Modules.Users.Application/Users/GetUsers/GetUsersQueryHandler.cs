using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Users.Application.Users.GetUsers;

internal sealed class GetUsersQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetUsersQuery, PagedUsersResponse>
{
    public async Task<Result<PagedUsersResponse>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string filter =
            """
            WHERE @Search IS NULL
               OR u.email ILIKE @Search
               OR (u.first_name || ' ' || u.last_name) ILIKE @Search
            """;

        const string sql =
            $"""
             SELECT COUNT(*)
             FROM users.users u
             {filter};

             SELECT
                 u.id AS {nameof(UserSummaryResponse.Id)},
                 u.email AS {nameof(UserSummaryResponse.Email)},
                 u.first_name AS {nameof(UserSummaryResponse.FirstName)},
                 u.last_name AS {nameof(UserSummaryResponse.LastName)},
                 ARRAY(
                     SELECT ur.role_name
                     FROM users.user_roles ur
                     WHERE ur.user_id = u.id
                     ORDER BY ur.role_name) AS {nameof(UserSummaryResponse.Roles)}
             FROM users.users u
             {filter}
             ORDER BY LOWER(u.first_name), LOWER(u.last_name), u.id
             LIMIT @PageSize OFFSET @Offset;
             """;

        string? search = string.IsNullOrWhiteSpace(request.Search)
            ? null
            : $"%{EscapeLikePattern(request.Search.Trim())}%";

        await using SqlMapper.GridReader grid = await connection.QueryMultipleAsync(
            sql,
            new
            {
                Search = search,
                request.PageSize,
                Offset = (request.Page - 1) * request.PageSize
            });

        int totalCount = await grid.ReadSingleAsync<int>();
        List<UserSummaryResponse> items = (await grid.ReadAsync<UserSummaryResponse>()).AsList();

        return new PagedUsersResponse(items, totalCount, request.Page, request.PageSize);
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
