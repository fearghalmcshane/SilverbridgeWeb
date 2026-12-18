using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class DraftPromptTests
{
    [Theory]
    [InlineData("Seniors v Ballymacnab, Sunday at 2.30pm in Silverbridge.", "Upcoming")]
    [InlineData("Club quiz Friday 8pm in the clubrooms, £5 a head.", "Upcoming")]
    [InlineData("Minors play Dromintee Wednesday, throw-in 7:00, away.", "Upcoming")]
    [InlineData("Seniors beat Ballymacnab 2-11 to 1-09 on Sunday at 2.30pm.", "Result")]
    [InlineData("Training at 7pm tonight is cancelled because of the weather.", "CalledOff")]
    [InlineData("New jerseys are in the club shop.", "General")]
    [InlineData("The replay after Silverbridge 1-10 Ballymacnab 1-10 is postponed.", "CalledOff")]
    [InlineData("Club quiz on 2026-12-18 at 8pm.", "Upcoming")]
    [InlineData("Club quiz on 18-12-2026 at 8pm.", "Upcoming")]
    [InlineData("Sad news: John Murphy died yesterday. Funeral Monday at 11am.", "SadNews")]
    [InlineData("Our condolences to the family.", "SadNews")]
    public void Classify_PicksTheKindOfPost(string brief, string expected) =>
        Assert.Equal(expected, DraftPrompt.Classify(brief).ToString());

    [Fact]
    public void User_AddsTheCheck_ExceptForUpcomingPosts()
    {
        string general = DraftPrompt.User(BriefKind.General, SocialChannel.WhatsApp, "New jerseys are in.");
        string upcoming = DraftPrompt.User(BriefKind.Upcoming, SocialChannel.WhatsApp, "Quiz at 8pm.");

        Assert.Contains("WhatsApp message", general, StringComparison.Ordinal);
        Assert.EndsWith("nothing else was added.", general, StringComparison.Ordinal);
        Assert.Contains("as JSON", upcoming, StringComparison.Ordinal);
        Assert.EndsWith("Brief:\nQuiz at 8pm.", upcoming, StringComparison.Ordinal);
        Assert.True(DraftPrompt.IsLaidOut(BriefKind.Result));
    }

    [Fact]
    public void User_UsesTheSadNewsInstruction_OnEveryChannel()
    {
        string prompt = DraftPrompt.User(BriefKind.SadNews, SocialChannel.Instagram, "Funeral on Monday.");

        Assert.Contains("no emoji, no hashtags", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Instagram", prompt, StringComparison.Ordinal);
    }
}
