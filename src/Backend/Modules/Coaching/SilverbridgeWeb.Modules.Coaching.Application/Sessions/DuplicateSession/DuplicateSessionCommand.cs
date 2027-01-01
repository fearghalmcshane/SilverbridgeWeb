using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.DuplicateSession;

public sealed record DuplicateSessionCommand(Guid SessionId, CoachingActor Actor) : ICommand<Guid>;
