using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.CreateDrill;

public sealed record CreateDrillCommand(DrillContent Content, CoachingActor Author) : ICommand<Guid>;
