using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResources;

internal sealed class GetResourcesQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetResourcesQuery, LibraryPage<ResourceSummaryResponse>>
{
    public async Task<Result<LibraryPage<ResourceSummaryResponse>>> Handle(
        GetResourcesQuery request,
        CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string where =
            $"""
             WHERE {LibraryFilter.Where}
               AND (@Category::text IS NULL OR category = @Category::text)
             """;

        const string sql =
            $"""
             SELECT COUNT(*) FROM coaching.resources {where};

             SELECT COUNT(*) FROM coaching.resources WHERE @CanManage AND status = 'Submitted';

             SELECT
                 id AS {nameof(ResourceSummaryResponse.Id)},
                 kind AS {nameof(ResourceSummaryResponse.Kind)},
                 title AS {nameof(ResourceSummaryResponse.Title)},
                 summary AS {nameof(ResourceSummaryResponse.Summary)},
                 category AS {nameof(ResourceSummaryResponse.Category)},
                 code AS {nameof(ResourceSummaryResponse.Code)},
                 player_group AS "{nameof(ResourceSummaryResponse.Group)}",
                 min_age AS {nameof(ResourceSummaryResponse.MinAge)},
                 max_age AS {nameof(ResourceSummaryResponse.MaxAge)},
                 status AS {nameof(ResourceSummaryResponse.Status)},
                 author_name AS {nameof(ResourceSummaryResponse.AuthorName)},
                 updated_at_utc AS {nameof(ResourceSummaryResponse.UpdatedAtUtc)}
             FROM coaching.resources
             {where}
             ORDER BY updated_at_utc DESC, id
             LIMIT @PageSize OFFSET @Offset;
             """;

        DynamicParameters parameters = request.Filter.ToParameters(request.Actor);
        parameters.Add("Category", request.Category?.ToString());

        await using SqlMapper.GridReader grid = await connection.QueryMultipleAsync(sql, parameters);

        int totalCount = await grid.ReadSingleAsync<int>();
        int awaitingReview = await grid.ReadSingleAsync<int>();
        List<ResourceSummaryResponse> items = (await grid.ReadAsync<ResourceSummaryResponse>()).AsList();

        return new LibraryPage<ResourceSummaryResponse>(
            items, totalCount, request.Filter.Page, request.Filter.PageSize, awaitingReview);
    }
}
