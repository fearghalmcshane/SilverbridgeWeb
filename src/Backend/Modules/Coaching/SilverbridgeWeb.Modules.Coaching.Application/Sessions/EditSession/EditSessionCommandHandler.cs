using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.EditSession;

internal sealed class EditSessionCommandHandler(
    ISessionRepository repository,
    IDrillRepository drillRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<EditSessionCommand>
{
    public async Task<Result> Handle(EditSessionCommand request, CancellationToken cancellationToken)
    {
        Session? session = await repository.GetAsync(request.SessionId, cancellationToken);
        if (session is null || !session.Publication.CanView(request.Actor))
        {
            return Result.Failure(SessionErrors.NotFound(request.SessionId));
        }

        IReadOnlyCollection<Drill> drills = await drillRepository.GetManyAsync(request.Content.GetDrillIds(), cancellationToken);

        Result result = session.Edit(request.Content, drills, request.ExpectedVersion, request.Actor, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}
