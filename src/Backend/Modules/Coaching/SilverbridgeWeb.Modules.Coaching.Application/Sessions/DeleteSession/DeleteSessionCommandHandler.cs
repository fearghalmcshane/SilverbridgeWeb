using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.DeleteSession;

internal sealed class DeleteSessionCommandHandler(ISessionRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteSessionCommand>
{
    public async Task<Result> Handle(DeleteSessionCommand request, CancellationToken cancellationToken)
    {
        Session? session = await repository.GetAsync(request.SessionId, cancellationToken);
        if (session is null || !session.Publication.CanView(request.Actor))
        {
            return Result.Failure(SessionErrors.NotFound(request.SessionId));
        }

        if (!session.Publication.CanDelete(request.Actor))
        {
            return Result.Failure(LibraryErrors.NotAllowed);
        }

        repository.Delete(session);

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}
