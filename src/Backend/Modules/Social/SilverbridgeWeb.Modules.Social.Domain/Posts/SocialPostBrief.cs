namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <summary>What the draft is written from.</summary>
/// <param name="Type">What the post is for.</param>
/// <param name="Points">The facts and points to get across, as notes.</param>
/// <param name="Tone">How it should sound, or null for what suits the type.</param>
/// <param name="Link">Someone else's post or page to share. It is added under the draft; the AI can't open it.</param>
/// <param name="IncludeIrish">Whether to put an Irish translation above the English.</param>
public sealed record SocialPostBrief(
    SocialPostType Type,
    string Points,
    SocialPostTone? Tone = null,
    string? Link = null,
    bool IncludeIrish = false);
