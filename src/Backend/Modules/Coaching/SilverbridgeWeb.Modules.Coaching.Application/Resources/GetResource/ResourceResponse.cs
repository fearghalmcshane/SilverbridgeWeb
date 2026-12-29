using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResource;

public sealed record ResourceResponse(
    Guid Id,
    ResourceKind Kind,
    ResourceContent Content,
    string? FileName,
    long? FileSizeInBytes,
    PublicationResponse Publication);
