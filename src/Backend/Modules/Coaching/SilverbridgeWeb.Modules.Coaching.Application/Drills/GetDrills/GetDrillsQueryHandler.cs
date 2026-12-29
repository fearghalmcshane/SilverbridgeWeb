using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrills;

internal sealed class GetDrillsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetDrillsQuery, LibraryPage<DrillSummaryResponse>>
{
    public async Task<Result<LibraryPage<DrillSummaryResponse>>> Handle(GetDrillsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string where =
            $"""
             WHERE {LibraryFilter.Where}
               AND (@Section::text IS NULL OR section = @Section::text)
               AND (@Setting::text IS NULL OR setting = @Setting::text)
               AND (@Focus = 0 OR (focus & @Focus) <> 0)
             """;

        const string sql =
            $"""
             SELECT COUNT(*) FROM coaching.drills {where};

             SELECT COUNT(*) FROM coaching.drills WHERE @CanManage AND status = 'Submitted';

             SELECT
                 id AS {nameof(DrillSummaryResponse.Id)},
                 title AS {nameof(DrillSummaryResponse.Title)},
                 summary AS {nameof(DrillSummaryResponse.Summary)},
                 section AS {nameof(DrillSummaryResponse.Section)},
                 setting AS {nameof(DrillSummaryResponse.Setting)},
                 focus AS {nameof(DrillSummaryResponse.Focus)},
                 code AS {nameof(DrillSummaryResponse.Code)},
                 player_group AS "{nameof(DrillSummaryResponse.Group)}",
                 min_age AS {nameof(DrillSummaryResponse.MinAge)},
                 max_age AS {nameof(DrillSummaryResponse.MaxAge)},
                 duration_minutes AS {nameof(DrillSummaryResponse.DurationMinutes)},
                 min_players AS {nameof(DrillSummaryResponse.MinPlayers)},
                 max_players AS {nameof(DrillSummaryResponse.MaxPlayers)},
                 status AS {nameof(DrillSummaryResponse.Status)},
                 author_name AS {nameof(DrillSummaryResponse.AuthorName)},
                 updated_at_utc AS {nameof(DrillSummaryResponse.UpdatedAtUtc)},
                 CASE WHEN diagram IS NOT NULL THEN jsonb_build_object(
                     'pitch', diagram -> 'pitch',
                     'steps', jsonb_build_array(diagram -> 'steps' -> 0))::text END AS {nameof(DrillSummaryResponse.DiagramJson)}
             FROM coaching.drills
             {where}
             ORDER BY updated_at_utc DESC, id
             LIMIT @PageSize OFFSET @Offset;
             """;

        DynamicParameters parameters = request.Filter.ToParameters(request.Actor);
        parameters.Add("Section", request.Section?.ToString());
        parameters.Add("Setting", request.Setting?.ToString());
        parameters.Add("Focus", (int)(request.Focus ?? DrillFocus.None));

        await using SqlMapper.GridReader grid = await connection.QueryMultipleAsync(sql, parameters);

        int totalCount = await grid.ReadSingleAsync<int>();
        int awaitingReview = await grid.ReadSingleAsync<int>();
        List<DrillSummaryResponse> items = (await grid.ReadAsync<DrillSummaryResponse>()).AsList();

        return new LibraryPage<DrillSummaryResponse>(
            items, totalCount, request.Filter.Page, request.Filter.PageSize, awaitingReview);
    }
}
