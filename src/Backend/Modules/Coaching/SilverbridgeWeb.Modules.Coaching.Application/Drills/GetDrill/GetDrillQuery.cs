using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrill;

public sealed record GetDrillQuery(Guid DrillId, CoachingActor Actor) : IQuery<DrillResponse>;
