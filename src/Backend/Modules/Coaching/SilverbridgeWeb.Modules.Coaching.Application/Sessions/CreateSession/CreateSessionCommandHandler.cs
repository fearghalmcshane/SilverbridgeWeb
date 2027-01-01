using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.CreateSession;

internal sealed class CreateSessionCommandHandler(
    ISessionRepository repository,
    IDrillRepository drillRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateSessionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateSessionCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<Drill> drills = await drillRepository.GetManyAsync(request.Content.GetDrillIds(), cancellationToken);

        Result<Session> session = Session.Create(request.Content, drills, request.Author, dateTimeProvider.UtcNow);
        if (session.IsFailure)
        {
            return Result.Failure<Guid>(session.Error);
        }

        repository.Insert(session.Value);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return session.Value.Id;
    }
}
