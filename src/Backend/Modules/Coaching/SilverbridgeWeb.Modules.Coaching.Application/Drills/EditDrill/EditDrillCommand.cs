using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.EditDrill;

public sealed record EditDrillCommand(Guid DrillId, DrillContent Content, int ExpectedVersion, CoachingActor Actor) : ICommand;
