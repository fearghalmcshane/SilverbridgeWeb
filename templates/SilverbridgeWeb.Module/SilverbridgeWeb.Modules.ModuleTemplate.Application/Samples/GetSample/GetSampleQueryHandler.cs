using System.Data.Common;
using Dapper;
using SilverbridgeWeb.Common.Application.Data;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.GetSample;

internal sealed class GetSampleQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetSampleQuery, SampleResponse>
{
    public async Task<Result<SampleResponse>> Handle(GetSampleQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

        const string sql =
            $"""
             SELECT
                 id AS {nameof(SampleResponse.Id)},
                 name AS {nameof(SampleResponse.Name)},
                 created_at_utc AS {nameof(SampleResponse.CreatedAtUtc)}
             FROM moduletemplate.samples
             WHERE id = @SampleId
             """;

        SampleResponse? sample = await connection.QuerySingleOrDefaultAsync<SampleResponse>(sql, request);

        if (sample is null)
        {
            return Result.Failure<SampleResponse>(SampleErrors.NotFound(request.SampleId));
        }

        return sample;
    }
}
