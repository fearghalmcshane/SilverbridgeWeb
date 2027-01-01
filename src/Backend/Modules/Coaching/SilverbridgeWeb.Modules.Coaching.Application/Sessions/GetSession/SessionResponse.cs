using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSession;

/// <param name="Drills">
/// The session's drills as they are now. One that was deleted, or that the person asking may not see, is left out.
/// </param>
public sealed record SessionResponse(
    Guid Id,
    SessionContent Content,
    IReadOnlyCollection<SessionDrillResponse> Drills,
    PublicationResponse Publication);
