namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// The AI that writes drafts: any service with OpenAI's chat completions API. Leave <see cref="Endpoint"/> out for
/// OpenAI itself, or point it at Ollama's <c>/v1</c> address for local development. Without a key and a model, posts
/// have to be written by hand.
/// </summary>
internal sealed class DraftingOptions
{
    /// <summary>The API's base address, ending in <c>/v1</c>. Empty means OpenAI.</summary>
    public Uri? Endpoint { get; init; }

    public string? ApiKey { get; init; }

    public string? Model { get; init; }

    /// <summary>Empty sends none, which some newer OpenAI models require.</summary>
    public float? Temperature { get; init; }

    /// <summary>Reasoning models count their thinking in this, so allow them more than the post needs.</summary>
    public int MaxOutputTokens { get; init; } = 1000;

    public int IntervalInSeconds { get; init; } = 5;

    /// <summary>How long one call may take. A small local model on a busy machine needs minutes.</summary>
    public int TimeoutInSeconds { get; init; } = 150;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model);
}
