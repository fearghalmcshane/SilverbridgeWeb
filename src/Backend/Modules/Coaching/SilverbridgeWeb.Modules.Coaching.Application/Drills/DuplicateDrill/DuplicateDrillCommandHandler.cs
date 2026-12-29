using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.DuplicateDrill;

internal sealed class DuplicateDrillCommandHandler(
    IDrillRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DuplicateDrillCommand, Guid>
{
    public async Task<Result<Guid>> Handle(DuplicateDrillCommand request, CancellationToken cancellationToken)
    {
        Drill? drill = await repository.GetAsync(request.DrillId, cancellationToken);
        if (drill is null || !drill.Publication.CanView(request.Actor))
        {
            return Result.Failure<Guid>(DrillErrors.NotFound(request.DrillId));
        }

        Drill copy = drill.Duplicate(request.Actor, dateTimeProvider.UtcNow);

        repository.Insert(copy);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return copy.Id;
    }
}
