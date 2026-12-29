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
        SocialPostBrief brief,
        CancellationToken cancellationToken = default)
    {
        if (chatClient is null || !_options.IsConfigured)
        {
            return Result.Failure<string>(SocialDraftErrors.NotConfigured);
        }

        SocialPostType type = DraftPrompt.TypeFor(brief);

        ChatResponseFormat? format = type switch
        {
            SocialPostType.Fixture or SocialPostType.Event => ChatResponseFormat.ForJsonSchema(UpcomingFacts.Schema, "upcoming"),
            SocialPostType.TeamLineout => ChatResponseFormat.ForJsonSchema(LineoutFacts.Schema, "lineout"),
            SocialPostType.Result => ChatResponseFormat.ForJsonSchema(ResultFacts.Schema, "result"),
            _ => null
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            string? text = await AskAsync(
                chatClient,
                attemptId,
                DraftPrompt.System,
                DraftPrompt.User(channel, brief),
                format,
                timeout.Token);

            if (text is null)
            {
                return Result.Failure<string>(SocialDraftErrors.Failed);
            }

            if (!DraftPrompt.IsLaidOut(type) && !DraftText.HasOnlyNumbersFrom(brief.Points, text))
            {
                logger.LogWarning("Social - Draft attempt {AttemptId} used a number that isn't in the notes", attemptId);

                return Result.Failure<string>(SocialDraftErrors.Failed);
            }

            string? draft = type switch
            {
                SocialPostType.Fixture or SocialPostType.Event =>
                    LayOut<UpcomingFacts>(text, facts => UpcomingPostLayout.Build(facts, brief.Points, type, channel)),
                SocialPostType.TeamLineout =>
                    LayOut<LineoutFacts>(text, facts => TeamLineoutLayout.Build(facts, brief.Points, channel)),
                SocialPostType.Result => LayOut<ResultFacts>(text, facts => ResultPostLayout.Build(facts, brief.Points, channel)),
                _ => text
            };

            if (string.IsNullOrWhiteSpace(draft))
            {
                logger.LogWarning("Social - Draft attempt {AttemptId} returned facts that could not be read", attemptId);

                return Result.Failure<string>(SocialDraftErrors.Failed);
            }

            if (brief.IncludeIrish)
            {
                string english = DraftText.WithoutEnding(draft);
                string? irish = await AskAsync(chatClient, attemptId, DraftPrompt.TranslatorSystem, english, null, timeout.Token);

                if (irish is null || !DraftText.KeepsTheFacts(english, irish))
                {
                    logger.LogWarning("Social - Draft attempt {AttemptId} has no Irish translation with the same facts", attemptId);

                    return Result.Failure<string>(SocialDraftErrors.Failed);
                }

                draft = DraftText.Paragraphs(irish, "—", draft);
            }

            // The layouts have emoji of their own, and a small model adds them to bad news despite the instruction.
            if (DraftPrompt.IsPlain(type) || brief.Tone == SocialPostTone.Sombre)
            {
                draft = DraftText.WithoutEmojiOrHashtags(draft);
            }

            return DraftText.ShowsLinks(channel) ? DraftText.Paragraphs(draft, brief.Link) : draft;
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

    /// <returns>The answer, or null when it is empty or anything but a natural stop, which means it was cut off or refused.</returns>
    private async Task<string?> AskAsync(
        IChatClient client,
        Guid attemptId,
        string system,
        string user,
        ChatResponseFormat? format,
        CancellationToken cancellationToken)
    {
        var chatOptions = new ChatOptions
        {
            Temperature = _options.Temperature,
            MaxOutputTokens = _options.MaxOutputTokens,
            ResponseFormat = format
        };

        ChatResponse response = await client.GetResponseAsync(
            [new(ChatRole.System, system), new(ChatRole.User, user)],
            chatOptions,
            cancellationToken);
        string text = response.Text.Trim();

        if (text.Length > 0 && (response.FinishReason is null || response.FinishReason == ChatFinishReason.Stop))
        {
            return text;
        }

        logger.LogWarning(
            "Social - Draft attempt {AttemptId} got an empty or unfinished answer ({FinishReason})",
            attemptId,
            response.FinishReason);

        return null;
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
