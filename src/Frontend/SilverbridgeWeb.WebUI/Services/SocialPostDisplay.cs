using MudBlazor;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services;

internal static class SocialPostDisplay
{
    /// <summary>In the order the form lists them.</summary>
    public static IReadOnlyList<SocialPostType> Types { get; } =
    [
        SocialPostType.Fixture,
        SocialPostType.TeamLineout,
        SocialPostType.Result,
        SocialPostType.Event,
        SocialPostType.Congratulations,
        SocialPostType.Greeting,
        SocialPostType.News,
        SocialPostType.Cancellation,
        SocialPostType.Bereavement
    ];

    public static string LabelFor(SocialPostType type) => type switch
    {
        SocialPostType.Fixture => "Match reminder",
        SocialPostType.TeamLineout => "Team lineout",
        SocialPostType.Result => "Match result",
        SocialPostType.Event => "Club event",
        SocialPostType.Greeting => "Greeting or thank you",
        SocialPostType.News => "News or anything else",
        SocialPostType.Cancellation => "Cancelled or changed",
        SocialPostType.Bereavement => "Bereavement notice",
        _ => type.ToString()
    };

    /// <summary>Example notes for each type, shown under the notes box.</summary>
    public static string ExampleFor(SocialPostType type) => type switch
    {
        SocialPostType.Fixture =>
            "Senior league\nSilverbridge v Ballymacnab\nSunday 18 October, throw-in 2.30pm, in Silverbridge\nReferee: name\nBig crowd wanted",
        SocialPostType.TeamLineout =>
            "Minors v Dromintee, championship quarter final\nWednesday 7pm, away\n1. Name\n2. Name\n3. Name\nSubs: Name, Name",
        SocialPostType.Result =>
            "Senior league\nSilverbridge 2-11 Ballymacnab 1-09\nStrong second half\nNext game Sunday week",
        SocialPostType.Event =>
            "Table quiz\nFriday 20 November, 8pm, clubrooms\n£5 a head\nRaising money for the juvenile teams",
        SocialPostType.Congratulations =>
            "Who: under-13 girls\nWhat: won the league\nThank the managers and parents",
        SocialPostType.Greeting =>
            "Christmas message from the committee\nThank volunteers, players and sponsors\nHappy and peaceful new year",
        SocialPostType.Cancellation =>
            "Under-10 training tonight is off\nPitch is waterlogged\nBack next Tuesday",
        SocialPostType.Bereavement =>
            "Full name and connection to the club\nFamily to sympathise with\nFuneral arrangements, if you have them",
        _ => "What the news is\nWhen it starts or happens\nWhat people should do"
    };

    /// <summary>Bad news is always written plainly, so it has no tone to choose.</summary>
    public static bool HasTone(SocialPostType? type) => type is not (SocialPostType.Bereavement or SocialPostType.Cancellation);

    public static string LabelFor(SocialPostStatus status) => status switch
    {
        SocialPostStatus.Drafting => "Writing draft",
        SocialPostStatus.DraftFailed => "Draft failed",
        SocialPostStatus.Drafted => "Ready for review",
        SocialPostStatus.Approved => "Approved",
        SocialPostStatus.Rejected => "Rejected",
        _ => status.ToString()
    };

    public static Color ColorFor(SocialPostStatus status) => status switch
    {
        SocialPostStatus.Drafting => Color.Info,
        SocialPostStatus.DraftFailed => Color.Error,
        SocialPostStatus.Drafted => Color.Primary,
        SocialPostStatus.Approved => Color.Success,
        _ => Color.Default
    };

    public static string IconFor(SocialChannel channel) => channel switch
    {
        SocialChannel.Facebook => Icons.Custom.Brands.Facebook,
        SocialChannel.Instagram => Icons.Custom.Brands.Instagram,
        SocialChannel.WhatsApp => Icons.Custom.Brands.WhatsApp,
        _ => Icons.Material.Outlined.Share
    };
}
