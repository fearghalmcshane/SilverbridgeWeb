using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.DeleteResource;

public sealed record DeleteResourceCommand(Guid ResourceId, CoachingActor Actor) : ICommand;
