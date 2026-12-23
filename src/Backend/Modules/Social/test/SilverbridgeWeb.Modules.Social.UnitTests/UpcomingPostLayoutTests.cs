using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class UpcomingPostLayoutTests
{
    [Fact]
    public void Build_LaysOutAFixture_WithOneEmojiLinePerDetail()
    {
        const string brief =
            "Senior league: Silverbridge v Ballymacnab, Sunday 18 October at 2.30pm in Silverbridge. Referee Sean Murphy.";
        var facts = new UpcomingFacts(
            Title: "Senior league match",
            Teams: "Silverbridge v Ballymacnab",
            Competition: "senior league",
            Date: "Sunday 18 October",
            Time: "2.30pm",
            Place: "Silverbridge",
            Referee: "Sean Murphy",
            Closing: "Come out and get behind the lads! 💪");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.Facebook);

        Assert.Equal(
            """
            FIXTURE

            🏆 Senior league
            🏐 Silverbridge v Ballymacnab
            📅 Sunday 18 October
            ⏱️ Throw-in 2.30pm
            📍 Silverbridge
            👤 Referee: Sean Murphy

            Come out and get behind the lads!

            Silverbridge Harps abú! 💙💛
            """.ReplaceLineEndings("\n"),
            post);
    }

    [Fact]
    public void Build_LaysOutAnEvent_AndDropsDetailsThatAreNotInTheBrief()
    {
        const string brief = "Club quiz Friday 8pm in the clubrooms, £5 a head.";
        var facts = new UpcomingFacts(
            Title: "Club quiz 🎉",
            Teams: "Silverbridge v Crossmaglen",
            Date: "Friday",
            Time: "8pm",
            Place: "the clubrooms",
            Referee: "Pat Smith",
            Price: "£5 a head");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Event, SocialChannel.WhatsApp);

        Assert.Equal("CLUB QUIZ\n\n📅 Friday\n🕒 8pm\n📍 The clubrooms\n🎟️ £5 a head", post);
    }

    [Fact]
    public void Build_SaysAway_WhenTheBriefGivesNoVenue()
    {
        const string brief = "Minors v Dromintee in the championship quarter final, Wednesday, throw-in 7pm, away.";
        var facts = new UpcomingFacts(Teams: "Minors v Dromintee", Date: "Wednesday", Time: "throw-in 7pm", Place: "Dromintee GAC");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.Instagram);

        Assert.Contains("⏱️ Throw-in 7pm\n📍 Away", post, StringComparison.Ordinal);
        Assert.DoesNotContain("GAC", post, StringComparison.Ordinal);
        Assert.EndsWith("#SilverbridgeHarps #ArmaghGAA #GAA", post, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_LeavesOutAReferee_TheBriefNeverMentions()
    {
        const string brief = "Seniors v Clann Eireann, Sunday 3pm. Sean Murphy is doing the teas.";
        var facts = new UpcomingFacts(Teams: "Seniors v Clann Eireann", Referee: "Sean Murphy");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.WhatsApp);

        Assert.DoesNotContain("Referee", post, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("12.30am", "Sunday 12 October")]
    [InlineData("10.30am", "Sunday 10 October")]
    public void Build_DropsATimeOrDate_MadeFromPartsOfTheBrief(string time, string date)
    {
        const string brief = "Under-12 blitz on Sunday 12 October at 10.30am.";
        var facts = new UpcomingFacts(Title: "Blitz", Date: date, Time: time);

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.WhatsApp);

        Assert.DoesNotContain(time == "12.30am" ? "🕒" : "📅", post, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_KeepsATime_WrittenWithASpace()
    {
        const string brief = "Club quiz Friday 8 pm, £20 a table of four.";
        var facts = new UpcomingFacts(Title: "Club quiz", Time: "8pm", Price: "20 pounds a table of four");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.WhatsApp);

        Assert.Equal("CLUB QUIZ\n\n🕒 8pm\n🎟️ 20 pounds a table of four", post);
    }

    [Fact]
    public void Build_TreatsInventedTeams_AsAnEvent()
    {
        const string brief = "Under-12 blitz at home on Saturday at 10am.";
        var facts = new UpcomingFacts(Title: "Under-12 blitz", Teams: "Silverbridge v Mullaghbawn", Time: "10am");

        string post = UpcomingPostLayout.Build(facts, brief, SocialPostType.Fixture, SocialChannel.WhatsApp);

        Assert.Equal("UNDER-12 BLITZ\n\n🕒 10am", post);
    }

    [Fact]
    public void WithoutEmojiOrHashtags_KeepsTheWords()
    {
        string text = DraftText.WithoutEmojiOrHashtags("Rest in peace ☘️ John 🙏 #SilverbridgeHarps");

        Assert.Equal("Rest in peace John", text);
    }
}
