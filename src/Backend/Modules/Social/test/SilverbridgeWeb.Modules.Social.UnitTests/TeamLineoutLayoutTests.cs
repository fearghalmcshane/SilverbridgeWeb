using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class TeamLineoutLayoutTests
{
    private const string Brief = "Minors v Dromintee, Wednesday 7pm, away. 1. Sean Murphy 2. Pat Kelly 3. Joe Byrne. Subs: Tom Hearty, Dan Quinn";

    private static readonly LineoutFacts Facts = new(Teams: "Minors v Dromintee", Date: "Wednesday", Time: "7pm", Closing: "Best of luck lads!")
    {
        Players = ["Sean Murphy", "2. Pat Kelly", "Joe Byrne"],
        Subs = ["Tom Hearty", "Dan Quinn"]
    };

    [Fact]
    public void Build_ListsTheTeamInOrder_ThenTheSubs() => Assert.Equal(
        """
        TEAM NEWS

        🏐 Minors v Dromintee
        📅 Wednesday
        ⏱️ Throw-in 7pm
        📍 Away

        1. Sean Murphy
        2. Pat Kelly
        3. Joe Byrne

        Subs: Tom Hearty, Dan Quinn

        Best of luck lads!

        Silverbridge Harps abú! 💙💛
        """.ReplaceLineEndings("\n"),
        TeamLineoutLayout.Build(Facts, Brief, SocialChannel.Facebook));

    [Fact]
    public void Build_LeavesOutNumbers_TheBriefDoesNotGive()
    {
        string? post = TeamLineoutLayout.Build(
            new LineoutFacts { Players = ["Sean Murphy", "Pat Kelly"] },
            "Sean Murphy, Pat Kelly",
            SocialChannel.WhatsApp);

        Assert.Contains("\n\nSean Murphy\nPat Kelly\n\n", post, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Sean Murphy,Pat Kelly,Joe Smith")]
    [InlineData("Sean Murphy,Pat Kelly,Pat Kelly")]
    [InlineData("")]
    public void Build_Fails_WhenANameIsWrongRepeatedOrMissing(string players) => Assert.Null(TeamLineoutLayout.Build(
        Facts with { Players = players.Split(',', StringSplitOptions.RemoveEmptyEntries) },
        Brief,
        SocialChannel.Facebook));

    [Fact]
    public void Build_Fails_WhenANumberedPlayerIsLeftOut() => Assert.Null(TeamLineoutLayout.Build(
        Facts with { Players = ["Sean Murphy", "Pat Kelly"], Subs = [] },
        Brief,
        SocialChannel.Facebook));
}
