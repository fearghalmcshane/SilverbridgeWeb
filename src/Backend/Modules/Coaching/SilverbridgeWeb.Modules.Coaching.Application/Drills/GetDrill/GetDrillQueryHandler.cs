using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrill;

/// <remarks>Reads through the repository, not Dapper, so the domain decides who may see and change the drill.</remarks>
internal sealed class GetDrillQueryHandler(IDrillRepository repository) : IQueryHandler<GetDrillQuery, DrillResponse>
{
    public async Task<Result<DrillResponse>> Handle(GetDrillQuery request, CancellationToken cancellationToken)
    {
        Drill? drill = await repository.GetAsync(request.DrillId, cancellationToken);
        if (drill is null || !drill.Publication.CanView(request.Actor))
        {
            return Result.Failure<DrillResponse>(DrillErrors.NotFound(request.DrillId));
        }

        return new DrillResponse(drill.Id, drill.GetContent(), PublicationResponse.From(drill.Publication, request.Actor));
    }
}
