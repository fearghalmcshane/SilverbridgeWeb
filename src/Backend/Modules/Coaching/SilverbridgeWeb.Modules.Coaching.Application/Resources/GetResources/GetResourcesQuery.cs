using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResources;

public sealed record GetResourcesQuery(
    LibraryFilter Filter,
    ResourceCategory? Category,
    CoachingActor Actor) : IQuery<LibraryPage<ResourceSummaryResponse>>;
