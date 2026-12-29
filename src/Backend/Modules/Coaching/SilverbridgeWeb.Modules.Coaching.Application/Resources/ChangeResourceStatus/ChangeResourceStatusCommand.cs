using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.ChangeResourceStatus;

public sealed record ChangeResourceStatusCommand(
    Guid ResourceId,
    PublicationAction Action,
    string? Note,
    int ExpectedVersion,
    CoachingActor Actor) : ICommand;
