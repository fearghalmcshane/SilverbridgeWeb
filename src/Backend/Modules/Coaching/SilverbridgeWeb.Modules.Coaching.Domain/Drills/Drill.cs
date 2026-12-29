using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public sealed class Drill : Entity
{
    public const int MaxTitleLength = 120;

    private Drill()
    {
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; }

    public string Summary { get; private set; }

    public DrillSection Section { get; private set; }

    public DrillSetting Setting { get; private set; }

    public DrillFocus Focus { get; private set; }

    public Audience Audience { get; private set; }

    public int DurationMinutes { get; private set; }

    public int MinPlayers { get; private set; }

    public int? MaxPlayers { get; private set; }

    public string? Equipment { get; private set; }

    public string? Setup { get; private set; }

    public string? CoachingPoints { get; private set; }

    public string? Easier { get; private set; }

    public string? Harder { get; private set; }

    public DrillDiagram? Diagram { get; private set; }

    public Publication Publication { get; private set; }

    public static Drill Create(DrillContent content, CoachingActor author, DateTime utcNow)
    {
        var drill = new Drill
        {
            Id = Ulid.NewUlid().ToGuid(),
            Publication = Publication.Start(author, utcNow)
        };

        drill.SetContent(content);

        return drill;
    }

    public Result Edit(DrillContent content, int expectedVersion, CoachingActor actor, DateTime utcNow)
    {
        Result result = Publication.RecordEdit(expectedVersion, actor, utcNow);
        if (result.IsSuccess)
        {
            SetContent(content);
        }

        return result;
    }

    public Result ChangeStatus(PublicationAction action, string? note, int expectedVersion, CoachingActor actor, DateTime utcNow) =>
        Publication.Apply(action, note, expectedVersion, actor, utcNow);

    /// <summary>A draft of their own for another coach to adapt.</summary>
    public Drill Duplicate(CoachingActor actor, DateTime utcNow)
    {
        const string suffix = " (copy)";
        string title = Title.Length + suffix.Length > MaxTitleLength ? Title[..(MaxTitleLength - suffix.Length)] : Title;

        return Create(GetContent() with { Title = title + suffix }, actor, utcNow);
    }

    public DrillContent GetContent() => new()
    {
        Title = Title,
        Summary = Summary,
        Section = Section,
        Setting = Setting,
        Focus = Focus,
        Audience = Audience,
        DurationMinutes = DurationMinutes,
        MinPlayers = MinPlayers,
        MaxPlayers = MaxPlayers,
        Equipment = Equipment,
        Setup = Setup,
        CoachingPoints = CoachingPoints,
        Easier = Easier,
        Harder = Harder,
        Diagram = Diagram
    };

    private void SetContent(DrillContent content)
    {
        Title = content.Title.Trim();
        Summary = content.Summary.Trim();
        Section = content.Section;
        Setting = content.Setting;
        Focus = content.Focus;
        Audience = content.Audience;
        DurationMinutes = content.DurationMinutes;
        MinPlayers = content.MinPlayers;
        MaxPlayers = content.MaxPlayers;
        Equipment = Clean(content.Equipment);
        Setup = Clean(content.Setup);
        CoachingPoints = Clean(content.CoachingPoints);
        Easier = Clean(content.Easier);
        Harder = Clean(content.Harder);
        Diagram = content.Diagram;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
