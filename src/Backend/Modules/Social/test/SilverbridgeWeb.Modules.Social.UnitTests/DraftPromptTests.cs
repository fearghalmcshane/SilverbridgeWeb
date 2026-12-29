using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class DraftPromptTests
{
    [Fact]
    public void User_AsksForFreshWording_WithExamplesAndTone_ForAGreeting()
    {
        string prompt = DraftPrompt.User(
            SocialChannel.WhatsApp,
            new SocialPostBrief(SocialPostType.Greeting, "Happy Christmas. Remember those who died this year.", SocialPostTone.Happy));

        Assert.Contains("in your own words", prompt, StringComparison.Ordinal);
        Assert.Contains("Examples of the style", prompt, StringComparison.Ordinal);
        Assert.Contains("WhatsApp message", prompt, StringComparison.Ordinal);
        Assert.Contains("Tone: happy", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Someone else's post", prompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(SocialPostType.Bereavement)]
    [InlineData(SocialPostType.Cancellation)]
    public void User_KeepsBadNewsPlain_WhateverTheToneAndChannel(SocialPostType type)
    {
        string prompt = DraftPrompt.User(SocialChannel.Instagram, new SocialPostBrief(type, "Funeral on Monday.", SocialPostTone.Excited));

        Assert.Contains("no emoji, no hashtags", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Instagram", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Tone:", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void User_DoesNotPointToALink_OnInstagram() => Assert.DoesNotContain(
        "Someone else's post",
        DraftPrompt.User(
            SocialChannel.Instagram,
            new SocialPostBrief(SocialPostType.News, "Blood drive in the hall.", Link: "https://example.com/post")),
        StringComparison.Ordinal);

    [Fact]
    public void User_NeverGivesTheAiTheLink()
    {
        string prompt = DraftPrompt.User(
            SocialChannel.Facebook,
            new SocialPostBrief(SocialPostType.News, "Blood drive in the hall.", Link: "https://example.com/post"));

        Assert.Contains("Someone else's post is shown", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("example.com", prompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Seniors beat Ballymacnab 2-11 to 1-09.", SocialPostType.Result)]
    [InlineData("Great win for the seniors on Sunday.", SocialPostType.News)]
    public void TypeFor_WritesAResultWithoutScores_AsNews(string points, SocialPostType expected) =>
        Assert.Equal(expected, DraftPrompt.TypeFor(new SocialPostBrief(SocialPostType.Result, points)));
}
