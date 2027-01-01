using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSessions;

public sealed record GetSessionsQuery(LibraryFilter Filter, CoachingActor Actor) : IQuery<LibraryPage<SessionSummaryResponse>>;
