using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class ResultPostLayoutTests
{
    private const string Brief = "Senior league: Silverbridge 2-11 Ballymacnab 1-09. Great second half.";

    private static readonly ResultFacts Facts = new(
        Competition: "Senior league",
        FirstTeam: "Silverbridge",
        FirstScore: "2-11",
        SecondTeam: "Ballymacnab",
        SecondScore: "1-09",
        Report: "A great second half from the lads. Well done lads! 👏");

    [Fact]
    public void Build_PutsTheScoresInABlock_ThenTheReport()
    {
        string? post = ResultPostLayout.Build(Facts, Brief, SocialChannel.Facebook);

        Assert.Equal(
            """
            RESULT
            Senior league
            Silverbridge 2-11
            v
            Ballymacnab 1-09

            A great second half from the lads. Well done lads! 👏
            """.ReplaceLineEndings("\n"),
            post);
    }

    [Theory]
    [InlineData("1-10", "Ballymacnab")]
    [InlineData("1-09", "Crossmaglen")]
    [InlineData("", "Ballymacnab")]
    [InlineData("2-11", "Ballymacnab")]
    public void Build_Refuses_WhenAScoreOrTeamIsNotInTheBrief(string secondScore, string secondTeam)
    {
        string? post = ResultPostLayout.Build(
            Facts with { SecondScore = secondScore, SecondTeam = secondTeam },
            Brief,
            SocialChannel.Facebook);

        Assert.Null(post);
    }

    [Fact]
    public void Build_Refuses_SwappedScores()
    {
        string? post = ResultPostLayout.Build(Facts with { FirstScore = "1-09", SecondScore = "2-11" }, Brief, SocialChannel.Facebook);

        Assert.Null(post);
    }

    [Fact]
    public void Build_Refuses_TeamsInTheWrongOrder()
    {
        const string brief = "Seniors 2-11 Ballymacnab 1-09.";

        string? post = ResultPostLayout.Build(
            Facts with { FirstTeam = "Ballymacnab", SecondTeam = "Seniors" },
            brief,
            SocialChannel.Facebook);

        Assert.Null(post);
    }

    [Fact]
    public void Build_LeavesOutACompetition_TheBriefDoesNotName()
    {
        string? post = ResultPostLayout.Build(Facts with { Competition = "Armagh Senior Championship" }, Brief, SocialChannel.Instagram);

        Assert.StartsWith("RESULT\nSilverbridge 2-11", post, StringComparison.Ordinal);
        Assert.EndsWith("#SilverbridgeHarps #ArmaghGAA #GAA", post, StringComparison.Ordinal);
    }
}
