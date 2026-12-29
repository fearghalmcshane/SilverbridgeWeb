using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Users.Domain.Users;

namespace SilverbridgeWeb.Modules.Users.Application.Users.GetCoaches;

internal sealed class GetCoachesQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetCoachesQuery, IReadOnlyCollection<CoachResponse>>
{
    private const int MaxMatches = 20;
    private const int MaxCoaches = 500;

    public async Task<Result<IReadOnlyCollection<CoachResponse>>> Handle(GetCoachesQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            $"""
             SELECT * FROM (
                 SELECT
                     u.id AS {nameof(CoachResponse.Id)},
                     u.email AS {nameof(CoachResponse.Email)},
                     u.first_name AS {nameof(CoachResponse.FirstName)},
                     u.last_name AS {nameof(CoachResponse.LastName)},
                     EXISTS (
                         SELECT 1
                         FROM users.user_roles ur
                         WHERE ur.user_id = u.id AND ur.role_name = @RoleName) AS {nameof(CoachResponse.IsCoach)}
                 FROM users.users u) people
             WHERE CASE WHEN @Search::text IS NULL THEN IsCoach
                   ELSE Email ILIKE @Search OR (FirstName || ' ' || LastName) ILIKE @Search END
             ORDER BY LOWER(FirstName), LOWER(LastName), Id
             LIMIT @Limit
             """;

        string? search = string.IsNullOrWhiteSpace(request.Search)
            ? null
            : $"%{EscapeLikePattern(request.Search.Trim())}%";

        return (await connection.QueryAsync<CoachResponse>(
            sql,
            new { Search = search, RoleName = Role.Coach.Name, Limit = search is null ? MaxCoaches : MaxMatches })).AsList();
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
