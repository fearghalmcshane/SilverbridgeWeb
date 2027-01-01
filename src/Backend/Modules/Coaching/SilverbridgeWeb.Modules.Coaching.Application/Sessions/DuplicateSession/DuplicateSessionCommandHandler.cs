using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.DuplicateSession;

internal sealed class DuplicateSessionCommandHandler(
    ISessionRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DuplicateSessionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(DuplicateSessionCommand request, CancellationToken cancellationToken)
    {
        Session? session = await repository.GetAsync(request.SessionId, cancellationToken);
        if (session is null || !session.Publication.CanView(request.Actor))
        {
            return Result.Failure<Guid>(SessionErrors.NotFound(request.SessionId));
        }

        Session copy = session.Duplicate(request.Actor, dateTimeProvider.UtcNow);

        repository.Insert(copy);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return copy.Id;
    }
}
