using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.EditResource;

public sealed record EditResourceCommand(
    Guid ResourceId,
    ResourceContent Content,
    int ExpectedVersion,
    CoachingActor Actor) : ICommand;
