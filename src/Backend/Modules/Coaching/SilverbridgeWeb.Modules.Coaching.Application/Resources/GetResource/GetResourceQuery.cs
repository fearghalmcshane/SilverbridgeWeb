using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResource;

public sealed record GetResourceQuery(Guid ResourceId, CoachingActor Actor) : IQuery<ResourceResponse>;
