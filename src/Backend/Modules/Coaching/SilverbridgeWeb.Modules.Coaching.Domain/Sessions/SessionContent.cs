using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

/// <summary>Everything a coach plans for a session.</summary>
public sealed record SessionContent
{
    public const int MaxItems = 40;

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string? Notes { get; init; }

    public Audience Audience { get; init; } = new(GaelicCode.Any, PlayerGroup.Everyone, Audience.YoungestAge, Audience.AdultAge);

    public IReadOnlyList<SessionItem> Items { get; init; } = [];

    public IReadOnlyList<Guid> GetDrillIds() => [.. Items.Select(item => item.DrillId).OfType<Guid>().Distinct()];
}
