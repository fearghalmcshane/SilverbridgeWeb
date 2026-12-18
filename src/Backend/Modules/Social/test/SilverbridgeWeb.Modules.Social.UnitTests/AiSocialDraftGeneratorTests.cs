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

    private static readonly DraftingOptions Configured = new() { ApiKey = "key", Model = "model", Temperature = 0.3f };

    [Fact]
    public async Task GenerateAsync_ReturnsTheAiText_ForAGeneralPost()
    {
        using var client = new FakeChatClient(_ => Answer("New jerseys are in! 🎉"));

        Result<string> result = await GenerateAsync(client, "New jerseys are in the club shop.");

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

        Result<string> result = await GenerateAsync(client, "Club quiz Friday 8pm.");

        Assert.Equal("QUIZ NIGHT\n\n📅 Friday\n🕒 8pm", result.Value);
        Assert.IsType<ChatResponseFormatJson>(client.Options!.ResponseFormat);
    }

    [Theory]
    [InlineData("John Murphy died. Funeral Monday.", "Rest in peace John. ☘️ #SilverbridgeHarps", "Rest in peace John.")]
    [InlineData("Training is cancelled tonight.", "Training is cancelled. 💪💙 #SilverbridgeHarps", "Training is cancelled.")]
    public async Task GenerateAsync_RemovesEmojiAndHashtags_FromBadNews(string brief, string answer, string expected)
    {
        using var client = new FakeChatClient(_ => Answer(answer));

        Result<string> result = await GenerateAsync(client, brief);

        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("A post that was cut", "length")]
    [InlineData(" ", "stop")]
    public async Task GenerateAsync_Fails_WhenTheAnswerIsUnfinishedOrEmpty(string text, string finishReason)
    {
        using var client = new FakeChatClient(_ => Answer(text, new ChatFinishReason(finishReason)));

        Result<string> result = await GenerateAsync(client, "New jerseys are in the club shop.");

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_Fails_WhenAFactIsNull()
    {
        using var client = new FakeChatClient(_ => Answer(
            """{"title":"Quiz night","teams":"","competition":"","date":"Friday","time":null,"place":"","referee":"","price":"","closing":""}"""));

        Result<string> result = await GenerateAsync(client, "Club quiz Friday 8pm.");

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_Fails_WhenUpcomingFactsAreNotJson()
    {
        using var client = new FakeChatClient(_ => Answer("Quiz on Friday at 8pm!"));

        Result<string> result = await GenerateAsync(client, "Club quiz Friday 8pm.");

        Assert.Equal(SocialDraftErrors.Failed, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_ReportsUnavailable_WhenTheAiCannotBeReached()
    {
        using var client = new FakeChatClient(_ => throw new ClientResultException("Connection refused"));

        Result<string> result = await GenerateAsync(client, "New jerseys are in the club shop.");

        Assert.Equal(SocialDraftErrors.Unavailable, result.Error);
    }

    [Fact]
    public async Task GenerateAsync_CallsNothing_WhenNotConfigured()
    {
        using var client = new FakeChatClient(_ => Answer("unused"));

        Result<string> result = await GenerateAsync(client, "Training", new DraftingOptions { Model = "model" });

        Assert.Equal(SocialDraftErrors.NotConfigured, result.Error);
        Assert.Null(client.Messages);
    }

    private static ChatResponse Answer(string text, ChatFinishReason? finishReason = null) =>
        new(new ChatMessage(ChatRole.Assistant, text)) { FinishReason = finishReason ?? ChatFinishReason.Stop };

    private static Task<Result<string>> GenerateAsync(FakeChatClient client, string brief, DraftingOptions? options = null)
    {
        var generator = new AiSocialDraftGenerator(
            client,
            Options.Create(options ?? Configured),
            NullLogger<AiSocialDraftGenerator>.Instance);

        return generator.GenerateAsync(AttemptId, SocialChannel.WhatsApp, brief, TestContext.Current.CancellationToken);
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
