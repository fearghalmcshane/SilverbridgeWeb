using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResources;

public sealed record ResourceSummaryResponse
{
    public Guid Id { get; init; }

    public ResourceKind Kind { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public ResourceCategory Category { get; init; }

    public GaelicCode Code { get; init; }

    public PlayerGroup Group { get; init; }

    public int MinAge { get; init; }

    public int MaxAge { get; init; }

    public PublicationStatus Status { get; init; }

    public string AuthorName { get; init; } = string.Empty;

    public DateTime UpdatedAtUtc { get; init; }
}
