using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrills;

public sealed record GetDrillsQuery(
    LibraryFilter Filter,
    DrillSection? Section,
    DrillSetting? Setting,
    DrillFocus? Focus,
    CoachingActor Actor) : IQuery<LibraryPage<DrillSummaryResponse>>;
