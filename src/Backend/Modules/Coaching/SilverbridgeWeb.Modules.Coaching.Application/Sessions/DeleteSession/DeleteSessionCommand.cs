using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.DeleteSession;

public sealed record DeleteSessionCommand(Guid SessionId, CoachingActor Actor) : ICommand;
