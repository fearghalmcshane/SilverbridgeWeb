using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSession;

public sealed record GetSessionQuery(Guid SessionId, CoachingActor Actor) : IQuery<SessionResponse>;
