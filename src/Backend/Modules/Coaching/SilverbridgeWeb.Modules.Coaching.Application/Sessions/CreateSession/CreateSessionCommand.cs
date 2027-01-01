using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.CreateSession;

public sealed record CreateSessionCommand(SessionContent Content, CoachingActor Author) : ICommand<Guid>;
