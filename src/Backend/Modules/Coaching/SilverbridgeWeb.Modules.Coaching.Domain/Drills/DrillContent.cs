using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

/// <summary>Everything a coach writes and draws for a drill.</summary>
public sealed record DrillContent
{
    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public DrillSection Section { get; init; }

    public DrillSetting Setting { get; init; }

    public DrillFocus Focus { get; init; }

    public Audience Audience { get; init; } = new(GaelicCode.Any, PlayerGroup.Everyone, Audience.YoungestAge, Audience.AdultAge);

    public int DurationMinutes { get; init; }

    public int MinPlayers { get; init; }

    public int? MaxPlayers { get; init; }

    public string? Equipment { get; init; }

    public string? Setup { get; init; }

    public string? CoachingPoints { get; init; }

    public string? Easier { get; init; }

    public string? Harder { get; init; }

    public DrillDiagram? Diagram { get; init; }
}
