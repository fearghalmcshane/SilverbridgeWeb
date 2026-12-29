using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResourceFile;

public sealed record GetResourceFileQuery(Guid ResourceId, CoachingActor Actor) : IQuery<ResourceFileResponse>;
