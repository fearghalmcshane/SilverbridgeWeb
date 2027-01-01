using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSessions;

internal sealed class GetSessionsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetSessionsQuery, LibraryPage<SessionSummaryResponse>>
{
    public async Task<Result<LibraryPage<SessionSummaryResponse>>> Handle(GetSessionsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            $"""
             SELECT COUNT(*) FROM coaching.sessions WHERE {LibraryFilter.Where};

             SELECT COUNT(*) FROM coaching.sessions WHERE @CanManage AND status = 'Submitted';

             SELECT
                 id AS {nameof(SessionSummaryResponse.Id)},
                 title AS {nameof(SessionSummaryResponse.Title)},
                 summary AS {nameof(SessionSummaryResponse.Summary)},
                 code AS {nameof(SessionSummaryResponse.Code)},
                 player_group AS "{nameof(SessionSummaryResponse.Group)}",
                 min_age AS {nameof(SessionSummaryResponse.MinAge)},
                 max_age AS {nameof(SessionSummaryResponse.MaxAge)},
                 (SELECT COALESCE(SUM((item ->> 'minutes')::int), 0)::int
                  FROM jsonb_array_elements(items) AS item) AS {nameof(SessionSummaryResponse.DurationMinutes)},
                 (SELECT COUNT(item ->> 'drillId')::int
                  FROM jsonb_array_elements(items) AS item) AS {nameof(SessionSummaryResponse.DrillCount)},
                 status AS {nameof(SessionSummaryResponse.Status)},
                 author_name AS {nameof(SessionSummaryResponse.AuthorName)},
                 updated_at_utc AS {nameof(SessionSummaryResponse.UpdatedAtUtc)}
             FROM coaching.sessions
             WHERE {LibraryFilter.Where}
             ORDER BY updated_at_utc DESC, id
             LIMIT @PageSize OFFSET @Offset;
             """;

        await using SqlMapper.GridReader grid =
            await connection.QueryMultipleAsync(sql, request.Filter.ToParameters(request.Actor));

        int totalCount = await grid.ReadSingleAsync<int>();
        int awaitingReview = await grid.ReadSingleAsync<int>();
        List<SessionSummaryResponse> items = (await grid.ReadAsync<SessionSummaryResponse>()).AsList();

        return new LibraryPage<SessionSummaryResponse>(
            items, totalCount, request.Filter.Page, request.Filter.PageSize, awaitingReview);
    }
}
