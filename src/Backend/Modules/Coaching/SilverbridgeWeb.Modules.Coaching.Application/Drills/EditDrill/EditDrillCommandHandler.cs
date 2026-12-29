using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.EditDrill;

internal sealed class EditDrillCommandHandler(
    IDrillRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<EditDrillCommand>
{
    public async Task<Result> Handle(EditDrillCommand request, CancellationToken cancellationToken)
    {
        Drill? drill = await repository.GetAsync(request.DrillId, cancellationToken);
        if (drill is null || !drill.Publication.CanView(request.Actor))
        {
            return Result.Failure(DrillErrors.NotFound(request.DrillId));
        }

        Result result = drill.Edit(request.Content, request.ExpectedVersion, request.Actor, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}
