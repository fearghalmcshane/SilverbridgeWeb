using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Library;

internal sealed record ChangeStatusRequest(PublicationAction Action, string? Note, int Version);
