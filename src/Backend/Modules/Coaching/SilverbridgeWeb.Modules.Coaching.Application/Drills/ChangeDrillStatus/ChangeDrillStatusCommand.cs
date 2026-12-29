using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.ChangeDrillStatus;

public sealed record ChangeDrillStatusCommand(
    Guid DrillId,
    PublicationAction Action,
    string? Note,
    int ExpectedVersion,
    CoachingActor Actor) : ICommand;
