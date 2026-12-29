using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.ChangeDrillStatus;

internal sealed class ChangeDrillStatusCommandHandler(
    IDrillRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeDrillStatusCommand>
{
    public async Task<Result> Handle(ChangeDrillStatusCommand request, CancellationToken cancellationToken)
    {
        Drill? drill = await repository.GetAsync(request.DrillId, cancellationToken);
        if (drill is null || !drill.Publication.CanView(request.Actor))
        {
            return Result.Failure(DrillErrors.NotFound(request.DrillId));
        }

        Result result = drill.ChangeStatus(
            request.Action, request.Note, request.ExpectedVersion, request.Actor, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}
