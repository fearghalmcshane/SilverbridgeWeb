using MudBlazor;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services.Coaching;

internal static class CoachingDisplay
{
    /// <summary>The club's age groups. A team is found by the oldest age it plays at.</summary>
    public static IReadOnlyList<int> TeamAges { get; } = [6, 8, 10, 12, 14, 16, 18, 20, Audience.AdultAge];

    public static IReadOnlyList<DrillFocus> Focuses { get; } =
        [.. Enum.GetValues<DrillFocus>().Where(focus => focus != DrillFocus.None)];

    public static string TeamLabel(int age) => age >= Audience.AdultAge ? "Adult" : $"Under {age}";

    public static string AgeLabel(int age) => age >= Audience.AdultAge ? "Adult" : $"{age}";

    public static string AgesLabel(int minAge, int maxAge) => (minAge, maxAge) switch
    {
        (<= Audience.YoungestAge, >= Audience.AdultAge) => "All ages",
        ( >= Audience.AdultAge, _) => "Adults",
        (_, >= Audience.AdultAge) => $"Age {minAge} to adult",
        (<= Audience.YoungestAge, _) => $"Up to age {maxAge}",
        _ when minAge == maxAge => $"Age {minAge}",
        _ => $"Ages {minAge} to {maxAge}"
    };

    public static string SuitsLabel(Audience audience) =>
        $"{AgesLabel(audience.MinAge, audience.MaxAge)}, {LabelFor(audience.Group).ToLowerInvariant()}";

    public static string PlayersLabel(int minPlayers, int? maxPlayers) => maxPlayers switch
    {
        null => $"{minPlayers} or more players",
        _ when maxPlayers == minPlayers => $"{minPlayers} players",
        _ => $"{minPlayers} to {maxPlayers} players"
    };

    public static string MinutesLabel(int minutes) => minutes switch
    {
        1 => "1 minute",
        < 60 => $"{minutes} minutes",
        _ when minutes % 60 == 0 => minutes == 60 ? "1 hour" : $"{minutes / 60} hours",
        _ => $"{minutes / 60} h {minutes % 60} min"
    };

    public static string DrillCountLabel(int count) => count == 1 ? "1 drill" : $"{count} drills";

    public static string FocusLabel(DrillFocus focus) =>
        string.Join(", ", Focuses.Where(value => focus.HasFlag(value)).Select(LabelFor));

    public static string LabelFor(GaelicCode code) => code switch
    {
        GaelicCode.Any => "Both codes",
        _ => code.ToString()
    };

    public static string LabelFor(PlayerGroup group) => group switch
    {
        PlayerGroup.Everyone => "Everyone",
        PlayerGroup.BoysAndMen => "Boys and men",
        PlayerGroup.GirlsAndWomen => "Girls and women",
        _ => group.ToString()
    };

    public static string LabelFor(DrillSection section) => section switch
    {
        DrillSection.WarmUp => "Warm-up",
        DrillSection.SmallSidedGame => "Small-sided game",
        DrillSection.FullGame => "Full game",
        DrillSection.CoolDown => "Cool-down",
        _ => section.ToString()
    };

    public static string LabelFor(DrillFocus focus) => focus switch
    {
        DrillFocus.Passing => "Passing and kicking",
        DrillFocus.Catching => "Catching",
        DrillFocus.Carrying => "Carrying and soloing",
        DrillFocus.Restarts => "Kick-outs and restarts",
        DrillFocus.DecisionMaking => "Decision making",
        _ => focus.ToString()
    };

    public static string LabelFor(ResourceCategory category) => category switch
    {
        ResourceCategory.Coaching => "Coaching",
        ResourceCategory.PlayerDevelopment => "Player development",
        ResourceCategory.Statistics => "Statistics and analysis",
        ResourceCategory.StrengthAndConditioning => "Strength and conditioning",
        ResourceCategory.InjuryPrevention => "Injury prevention",
        ResourceCategory.RulesAndRefereeing => "Rules and refereeing",
        _ => category.ToString()
    };

    public static string LabelFor(PublicationStatus status) => status switch
    {
        PublicationStatus.Submitted => "Waiting for approval",
        PublicationStatus.Published => "In the library",
        _ => status.ToString()
    };

    public static string LabelFor(PublicationAction action) => action switch
    {
        PublicationAction.Submit => "Send for approval",
        PublicationAction.Withdraw => "Take back to change",
        PublicationAction.Publish => "Publish to all coaches",
        PublicationAction.Return => "Send back with a note",
        PublicationAction.Archive => "Take out of the library",
        PublicationAction.Restore => "Put back in the library",
        _ => action.ToString()
    };

    public static string DoneMessageFor(PublicationAction action) => action switch
    {
        PublicationAction.Submit => "Sent to the Coaching Officer.",
        PublicationAction.Withdraw => "Back in your drafts.",
        PublicationAction.Publish => "Published. Every coach can see it now.",
        PublicationAction.Return => "Sent back to its author.",
        PublicationAction.Archive => "Taken out of the library.",
        _ => "Back in the library."
    };

    public static string IconFor(ResourceKind kind) => kind switch
    {
        ResourceKind.Guide => Icons.Material.Outlined.MenuBook,
        ResourceKind.Link => Icons.Material.Outlined.Link,
        _ => Icons.Material.Outlined.Description
    };

    public static string FileSizeLabel(long bytes) =>
        bytes >= 1024 * 1024 ? $"{bytes / (1024d * 1024d):0.#} MB" : $"{Math.Max(1, bytes / 1024)} KB";
}
