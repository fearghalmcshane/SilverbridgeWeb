using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSession;

public sealed record SessionDrillResponse(Guid Id, DrillContent Content, PublicationStatus Status);
