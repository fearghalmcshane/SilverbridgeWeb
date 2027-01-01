using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.EditSession;

public sealed record EditSessionCommand(Guid SessionId, SessionContent Content, int ExpectedVersion, CoachingActor Actor) : ICommand;
