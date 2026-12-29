using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrill;

public sealed record DrillResponse(Guid Id, DrillContent Content, PublicationResponse Publication);
