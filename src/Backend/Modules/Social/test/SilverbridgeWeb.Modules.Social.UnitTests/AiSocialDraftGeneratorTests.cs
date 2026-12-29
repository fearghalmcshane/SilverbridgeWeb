using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;
using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class AiSocialDraftGeneratorTests
{
    private static readonly Guid AttemptId = Guid.Parse("0198a000-0000-7000-8000-000000000002");

    private static readonly SocialPostBrief News = new(SocialPostType.News, "New jerseys are in the club shop.");

    private static readonly DraftingOptions Configured = new() { ApiKey = "key", Model = "model", Temperature = 0.3f };

    [Fact]
    public async Task GenerateAsync_ReturnsTheAiText_ForAGeneralPost()
    {
        using var client = new FakeChatClient(_ => Answer("New jerseys are in! 🎉"));

        Result<string> result = await GenerateAsync(client, News);

        Assert.Equal("New jerseys are in! 🎉", result.Value);
        Assert.Null(client.Options!.ResponseFormat);
        Assert.Equal(0.3f, client.Options.Temperature);
        Assert.Equal(ChatRole.System, client.Messages![0].Role);
        Assert.Contains("New jerseys are in the club shop.", client.Messages[1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenerateAsync_AsksForFacts_AndLaysOutAnUpcomingPost()
    {
        using var client = new FakeChatClient(_ => Answer(
            """{"title":"Quiz night","teams":"","competition":"","date":"Friday","time":"8pm","place":"","referee":"","price":"","closing":""}"""));

        Result<string> result = await GenerateAsync(client, new SocialPostBrief(SocialPostType.Event, "Club quiz Friday 8pm."));

        Assert.Equal("QUIZ NIGHT\n\n📅 Friday\n🕒 8pm", result.Value);
        Assert.IsType<ChatResponseFormatJson>(client.Options!.ResponseFormat);
    }

    [Theory]
    [InlineData(SocialPostType.Bereavement, null, "Rest in peace John. ☘️ #SilverbridgeHarps", "Rest in peace John.")]
    [InlineData(SocialPostType.Cancellation, null, "Training is cancelled. 💪💙 #SilverbridgeHarps", "Training is cancelled.")]
    [InlineData(SocialPostType.Greeting, SocialPostTone.Sombre, "Thinking of you all. 💙", "Thinking of you all.")]
    public async Task GenerateAsync_RemovesEmojiAndHashtags_FromBadNews(
        SocialPostType type,
        SocialPostTone? tone,
        string answer,
        string expected)
    {
        using var client = new FakeChatClient(_ => Answer(answer));

        Result<string> result = await GenerateAsync(client, new SocialPostBrief(type, "Notes", tone));

        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public async Task GenerateAsync_RemovesEmoji_FromASombreLaidOutPost_InBothLanguages()
    {
        using var client = new FakeChatClient(messages => Answer(messages[0].Text == DraftPrompt.TranslatorSystem
            ? "AIFREANN CUIMHNEACHÁIN\n\n📅 Dé hAoine\n🕒 8 i.n."
            : """{"title":"Memorial Mass","teams":"","competition":"","date":"Friday","time":"8pm","place":"","referee":"","price":"","closing":""}"""));

        Result<string> result = await GenerateAsync(
            client,
            new SocialPostBrief(SocialPostType.Event, "Memorial Mass Friday 8pm.", SocialPostTone.Sombre, IncludeIrish: true));

        Assert.Equal("AIFREANN CUIMHNEACHÁIN\n\nDé hAoine\n8 i.n.\n\n—\n\nMEMORIAL MASS\n\nFriday\n8pm", result.Value);
    }

    [Theory]
    [InlineData(SocialChannel.Facebook, "Give blood on Friday.\n\nhttps://example.com/post")]
    [InlineData(SocialChannel.Instagram, "Give blood on Friday.")]
    public async Task GenerateAsync_AddsTheLink_WhereItWorks(SocialChannel channel, string expected)
    {
        using var client = new FakeChatClient(_ => Answer("Give blood on Friday."));

        Result<string> result = await GenerateAsync(client, News with { Link = "https://example.com/post" }, channel: channel);

        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("A post that was cut", "length")]
    [InlineData(" ", "stop")]
    public async Task GenerateAsync_Fails_WhenTheAnswerIsUnfinishedOrEmpty(string text, string finishReason)
    {
        using var client = new FakeChatClient(_ => Answer(text, new ChatFinishReason(finishReason)));

        Result<string> result = await GenerateAsync(client, News);

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_Fails_WhenAFactIsNull()
    {
        using var client = new FakeChatClient(_ => Answer(
            """{"title":"Quiz night","teams":"","competition":"","date":"Friday","time":null,"place":"","referee":"","price":"","closing":""}"""));

        Result<string> result = await GenerateAsync(client, new SocialPostBrief(SocialPostType.Event, "Club quiz Friday 8pm."));

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_Fails_WhenUpcomingFactsAreNotJson()
    {
        using var client = new FakeChatClient(_ => Answer("Quiz on Friday at 8pm!"));

        Result<string> result = await GenerateAsync(client, new SocialPostBrief(SocialPostType.Event, "Club quiz Friday 8pm."));

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Theory]
    [InlineData("Well done to our U13 girls!", true)]
    [InlineData("Well done to our under-13s. Bring on 2024!", false)]
    public async Task GenerateAsync_RefusesANumber_TheNotesDoNotGive(string answer, bool isAccepted)
    {
        using var client = new FakeChatClient(_ => Answer(answer));

        Result<string> result = await GenerateAsync(client, new SocialPostBrief(SocialPostType.Congratulations, "Under-13 girls won the league"));

        Assert.Equal(isAccepted, result.IsSuccess);
    }

    [Fact]
    public async Task GenerateAsync_PutsTheIrishFirst_WithoutRepeatingTheHashtags()
    {
        using var client = new FakeChatClient(messages => Answer(
            messages[0].Text == DraftPrompt.TranslatorSystem ? "Geansaithe nua! 🎉" : "New jerseys! 🎉\n\n#GAA"));

        Result<string> result = await GenerateAsync(client, News with { IncludeIrish = true, Link = "https://example.com" });

        Assert.Equal("New jerseys! 🎉", client.Messages![1].Text);
        Assert.Equal("Geansaithe nua! 🎉\n\n—\n\nNew jerseys! 🎉\n\n#GAA\n\nhttps://example.com", result.Value);
    }

    [Theory]
    [InlineData("Oíche Dé hAoine, 8 i.n.", true)]
    [InlineData("Oíche Dé hAoine, 9 i.n.", false)]
    [InlineData("Oíche Dé hAoine", false)]
    public async Task GenerateAsync_RefusesIrish_WithDifferentNumbers(string irish, bool isAccepted)
    {
        using var client = new FakeChatClient(messages => Answer(
            messages[0].Text == DraftPrompt.TranslatorSystem ? irish : "Friday night, 8pm"));

        Result<string> result = await GenerateAsync(
            client,
            new SocialPostBrief(SocialPostType.News, "Open Friday night 8pm", IncludeIrish: true));

        Assert.Equal(isAccepted, result.IsSuccess);
    }

    [Theory]
    [InlineData("1. Sean Murphy", true)]
    [InlineData("1. Seán Ó Murchú", false)]
    public void KeepsTheFacts_RefusesATranslatedPlayer(string line, bool isKept) =>
        Assert.Equal(isKept, DraftText.KeepsTheFacts("TEAM NEWS\n\n1. Sean Murphy", $"SCÉALA FOIRNE\n\n{line}"));

    [Theory]
    [InlineData("Tickets £5, doors 5pm", "Doirse 5 i.n., ticéid £5", true)]
    [InlineData("Tickets £5, doors 5pm", "Ticéid £5", false)]
    [InlineData("We won 2-11 to 1-09", "Bhuamar 2-11 in aghaidh 1-09", true)]
    [InlineData("We won 2-11 to 1-09", "Bhuamar 11-2 in aghaidh 1-09", false)]
    public void KeepsTheFacts_CountsRepeatedNumbers_AndKeepsScoresWhole(string english, string irish, bool isKept) =>
        Assert.Equal(isKept, DraftText.KeepsTheFacts(english, irish));

    [Fact]
    public async Task GenerateAsync_ReportsUnavailable_WhenTheAiCannotBeReached()
    {
        using var client = new FakeChatClient(_ => throw new ClientResultException("Connection refused"));

        Result<string> result = await GenerateAsync(client, News);

        Assert.Equal(SocialDraftErrors.Unavailable, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_CallsNothing_WhenNotConfigured()
    {
        using var client = new FakeChatClient(_ => Answer("unused"));

        Result<string> result = await GenerateAsync(client, News, new DraftingOptions { Model = "model" });

        Assert.Equal(SocialDraftErrors.NotConfigured, result.Error);
        Assert.Null(client.Messages);
    }

    private static ChatResponse Answer(string text, ChatFinishReason? finishReason = null) =>
        new(new ChatMessage(ChatRole.Assistant, text)) { FinishReason = finishReason ?? ChatFinishReason.Stop };

    private static Task<Result<string>> GenerateAsync(
        FakeChatClient client,
        SocialPostBrief brief,
        DraftingOptions? options = null,
        SocialChannel channel = SocialChannel.WhatsApp)
    {
        var generator = new AiSocialDraftGenerator(
            client,
            Options.Create(options ?? Configured),
            NullLogger<AiSocialDraftGenerator>.Instance);

        return generator.GenerateAsync(AttemptId, channel, brief, TestContext.Current.CancellationToken);
    }

    private sealed class FakeChatClient(Func<IList<ChatMessage>, ChatResponse> answer) : IChatClient
    {
        public IList<ChatMessage>? Messages { get; private set; }

        public ChatOptions? Options { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Messages = [.. messages];
            Options = options;

            return Task.FromResult(answer(Messages));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
