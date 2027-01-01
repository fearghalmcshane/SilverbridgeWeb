using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSession;

/// <remarks>Reads through the repositories, not Dapper, so the domain decides who may see the session and its drills.</remarks>
internal sealed class GetSessionQueryHandler(ISessionRepository repository, IDrillRepository drillRepository)
    : IQueryHandler<GetSessionQuery, SessionResponse>
{
    public async Task<Result<SessionResponse>> Handle(GetSessionQuery request, CancellationToken cancellationToken)
    {
        Session? session = await repository.GetAsync(request.SessionId, cancellationToken);
        if (session is null || !session.Publication.CanView(request.Actor))
        {
            return Result.Failure<SessionResponse>(SessionErrors.NotFound(request.SessionId));
        }

        SessionContent content = session.GetContent();
        IReadOnlyCollection<Drill> drills = await drillRepository.GetManyAsync(content.GetDrillIds(), cancellationToken);

        return new SessionResponse(
            session.Id,
            content,
            [
                .. drills
                    .Where(drill => drill.Publication.Status != PublicationStatus.Archived && drill.Publication.CanView(request.Actor))
                    .Select(drill => new SessionDrillResponse(drill.Id, drill.GetContent(), drill.Publication.Status))
            ],
            PublicationResponse.From(session.Publication, request.Actor));
    }
}
