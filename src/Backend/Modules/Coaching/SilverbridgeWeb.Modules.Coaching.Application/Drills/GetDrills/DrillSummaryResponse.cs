using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrills;

public sealed record DrillSummaryResponse
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public DrillSection Section { get; init; }

    public DrillSetting Setting { get; init; }

    public DrillFocus Focus { get; init; }

    public GaelicCode Code { get; init; }

    public PlayerGroup Group { get; init; }

    public int MinAge { get; init; }

    public int MaxAge { get; init; }

    public int DurationMinutes { get; init; }

    public int MinPlayers { get; init; }

    public int? MaxPlayers { get; init; }

    public PublicationStatus Status { get; init; }

    public string AuthorName { get; init; } = string.Empty;

    public DateTime UpdatedAtUtc { get; init; }

    /// <summary>The first step only, for the picture in the list.</summary>
    public DrillDiagram? Diagram => DiagramJson is null ? null : DrillDiagram.FromJson(DiagramJson);

    internal string? DiagramJson { get; init; }
}
