using System.ClientModel;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// Writes a draft with the configured AI (Ollama locally, OpenAI in production). For something coming up, the AI only
/// picks out the facts and <see cref="UpcomingPostLayout"/> writes the post, so invented details are dropped.
/// </summary>
/// <param name="chatClient">Null when <see cref="DraftingOptions.IsConfigured"/> is false.</param>
internal sealed class AiSocialDraftGenerator(
    IChatClient? chatClient,
    IOptions<DraftingOptions> options,
    ILogger<AiSocialDraftGenerator> logger) : ISocialDraftGenerator
{
    // A null field (despite the schema) is then a JsonException: a failed attempt, not a crash.
    private static readonly JsonSerializerOptions FactsJson = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true };

    private readonly DraftingOptions _options = options.Value;

    public TimeSpan Timeout => TimeSpan.FromSeconds(_options.TimeoutInSeconds);

    public async Task<Result<string>> GenerateAsync(
        Guid attemptId,
        SocialChannel channel,
        string brief,
        CancellationToken cancellationToken = default)
    {
        if (chatClient is null || !_options.IsConfigured)
        {
            return Result.Failure<string>(SocialDraftErrors.NotConfigured);
        }

        BriefKind kind = DraftPrompt.Classify(brief);

        ChatMessage[] messages =
        [
            new(ChatRole.System, DraftPrompt.System),
            new(ChatRole.User, DraftPrompt.User(kind, channel, brief))
        ];

        var chatOptions = new ChatOptions
        {
            Temperature = _options.Temperature,
            MaxOutputTokens = _options.MaxOutputTokens,
            ResponseFormat = kind switch
            {
                BriefKind.Upcoming => ChatResponseFormat.ForJsonSchema(UpcomingFacts.Schema, "upcoming"),
                BriefKind.Result => ChatResponseFormat.ForJsonSchema(ResultFacts.Schema, "result"),
                _ => null
            }
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            ChatResponse response = await chatClient.GetResponseAsync(messages, chatOptions, timeout.Token);
            string text = response.Text.Trim();

            // Anything but a natural stop means the post was cut off or refused.
            if (text.Length == 0 || response.FinishReason is { } reason && reason != ChatFinishReason.Stop)
            {
                logger.LogWarning(
                    "Social - Draft attempt {AttemptId} got an empty or unfinished answer ({FinishReason})",
                    attemptId,
                    response.FinishReason);

                return Result.Failure<string>(SocialDraftErrors.Failed);
            }

            string? draft = kind switch
            {
                BriefKind.Upcoming => LayOut<UpcomingFacts>(text, facts => UpcomingPostLayout.Build(facts, brief, channel)),
                BriefKind.Result => LayOut<ResultFacts>(text, facts => ResultPostLayout.Build(facts, brief, channel)),
                // A small model adds emoji to bad news despite the instruction.
                BriefKind.SadNews or BriefKind.CalledOff => DraftText.WithoutEmojiOrHashtags(text),
                _ => text
            };

            if (string.IsNullOrWhiteSpace(draft))
            {
                logger.LogWarning("Social - Draft attempt {AttemptId} returned facts that could not be read", attemptId);

                return Result.Failure<string>(SocialDraftErrors.Failed);
            }

            return draft;
        }
        catch (ClientResultException exception) when (exception.Status is >= 400 and < 500 and not 408 and not 429)
        {
            // A bad key, an unknown model or a request the service won't take: trying again won't help much, but the
            // module retries a few times anyway, and the person can always write the post.
            logger.LogWarning(exception, "Social - Draft attempt {AttemptId} was refused with status {Status}", attemptId, exception.Status);

            return Result.Failure<string>(SocialDraftErrors.Failed);
        }
        catch (Exception exception) when (
            exception is ClientResultException or HttpRequestException ||
            exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Social - Draft attempt {AttemptId} could not reach the AI", attemptId);

            return Result.Failure<string>(SocialDraftErrors.Unavailable);
        }
    }

    /// <remarks>A field the model leaves out takes its default, an empty string: "the brief doesn't say".</remarks>
    private static string? LayOut<TFacts>(string json, Func<TFacts, string?> build)
    {
        try
        {
            TFacts? facts = JsonSerializer.Deserialize<TFacts>(json, FactsJson);

            return facts is null ? null : build(facts);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
