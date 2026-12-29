using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.DuplicateDrill;

public sealed record DuplicateDrillCommand(Guid DrillId, CoachingActor Actor) : ICommand<Guid>;
