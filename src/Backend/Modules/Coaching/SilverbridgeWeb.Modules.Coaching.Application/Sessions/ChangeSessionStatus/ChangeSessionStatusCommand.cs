using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.ChangeSessionStatus;

public sealed record ChangeSessionStatusCommand(
    Guid SessionId,
    PublicationAction Action,
    string? Note,
    int ExpectedVersion,
    CoachingActor Actor) : ICommand;
