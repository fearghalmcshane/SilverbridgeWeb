using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.DeleteDrill;

public sealed record DeleteDrillCommand(Guid DrillId, CoachingActor Actor) : ICommand;
