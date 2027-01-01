using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services.Coaching;

#pragma warning disable CA1515 // Component parameters must be public, so the types they carry are too.
/// <param name="Start">Minutes from the start of the session.</param>
/// <param name="Drill"><see langword="null"/> for another activity, or a drill that can't be shown.</param>
public sealed record SessionPart(SessionItem Item, int Number, int Start, DrillContent? Drill)
{
    public int End => Start + Item.Minutes;

    /// <summary>The drill was deleted or taken out of the library.</summary>
    public bool IsMissing => Item.DrillId is not null && Drill is null;

    public string Title => Drill?.Title ?? Item.Title ?? "Deleted drill";
}
#pragma warning restore CA1515

/// <param name="Numbers">The parts of the session that use the drill.</param>
internal sealed record SessionDrillSheet(DrillContent Drill, string Numbers, string Time, string Note);

/// <summary>What a coach needs to know before a session, worked out from its parts.</summary>
internal sealed class SessionPlan
{
    public SessionPlan(SessionDetails session)
    {
        var drills = session.Drills.ToDictionary(drill => drill.Id, drill => drill.Content);
        List<SessionPart> parts = [];

        foreach (SessionItem item in session.Content.Items)
        {
            parts.Add(new SessionPart(
                item, parts.Count + 1, TotalMinutes, item.DrillId is { } id ? drills.GetValueOrDefault(id) : null));
            TotalMinutes += item.Minutes;
        }

        Parts = parts;
        DrillSheets =
        [
            .. parts.Where(part => part.Drill is not null)
                .GroupBy(part => part.Item.DrillId)
                .Select(uses => CreateSheet([.. uses]))
        ];
        PlayersNeeded = drills.Count == 0 ? null : drills.Values.Max(drill => drill.MinPlayers);
        Equipment =
        [
            .. parts.Where(part => !string.IsNullOrWhiteSpace(part.Drill?.Equipment))
                .DistinctBy(part => part.Item.DrillId)
                .Select(part => (part.Title, part.Drill!.Equipment!))
        ];
    }

    public IReadOnlyList<SessionPart> Parts { get; }

    /// <summary>Each drill once, however often the session uses it.</summary>
    public IReadOnlyList<SessionDrillSheet> DrillSheets { get; }

    public int TotalMinutes { get; }

    /// <summary>The most that any one drill needs.</summary>
    public int? PlayersNeeded { get; }

    public IReadOnlyList<(string Drill, string Equipment)> Equipment { get; }

    private static SessionDrillSheet CreateSheet(SessionPart[] uses)
    {
        string[] notes =
        [
            .. uses.Where(use => !string.IsNullOrWhiteSpace(use.Item.Note))
                .Select(use => uses.Length == 1 ? use.Item.Note! : $"({use.Number}) {use.Item.Note}")
        ];

        return new SessionDrillSheet(
            uses[0].Drill!,
            string.Join(", ", uses.Select(use => use.Number)),
            string.Join(", then ", uses.Select(use => CoachingDisplay.MinutesLabel(use.Item.Minutes))),
            string.Join(" ", notes));
    }
}
