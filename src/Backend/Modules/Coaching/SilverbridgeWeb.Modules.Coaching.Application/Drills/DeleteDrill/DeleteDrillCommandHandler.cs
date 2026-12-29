using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.DeleteDrill;

internal sealed class DeleteDrillCommandHandler(IDrillRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteDrillCommand>
{
    public async Task<Result> Handle(DeleteDrillCommand request, CancellationToken cancellationToken)
    {
        Drill? drill = await repository.GetAsync(request.DrillId, cancellationToken);
        if (drill is null || !drill.Publication.CanView(request.Actor))
        {
            return Result.Failure(DrillErrors.NotFound(request.DrillId));
        }

        if (!drill.Publication.CanDelete(request.Actor))
        {
            return Result.Failure(LibraryErrors.NotAllowed);
        }

        repository.Delete(drill);

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}
