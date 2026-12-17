using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

internal static partial class DraftText
{
    /// <summary>The club's sign-off, as the PRO writes it.</summary>
    public const string SignOff = "Silverbridge Harps abú! 💙💛";

    /// <summary>
    /// The PRO rarely uses hashtags on Facebook and never on WhatsApp. Instagram is found through them, so it gets a few.
    /// </summary>
    public static string? Hashtags(SocialChannel channel) =>
        channel == SocialChannel.Instagram ? "#SilverbridgeHarps #ArmaghGAA #GAA" : null;

    /// <summary>Joins the parts of a post with blank lines, leaving out empty ones.</summary>
    public static string Paragraphs(params string?[] parts) =>
        string.Join("\n\n", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));

    /// <summary>Removes emoji (with their joiners and variation selectors) and hashtags, then tidies the spaces.</summary>
    public static string WithoutEmojiOrHashtags(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (Rune rune in Hashtag().Replace(text, string.Empty).EnumerateRunes())
        {
            bool isEmoji = Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol
                || rune.Value is 0x200D or 0xFE0F or 0x20E3;
            if (!isEmoji)
            {
                builder.Append(rune);
            }
        }

        return ExtraSpaces().Replace(builder.ToString(), " ").Trim();
    }

    /// <summary>Lower-case words and numbers, with "£5" read as "5".</summary>
    public static string[] Words(string text) =>
        [.. WordPattern().Matches(Pounds().Replace(text.ToLowerInvariant(), "$1")).Select(match => match.Value)];

    [GeneratedRegex(@"#\w+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Hashtag();

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ExtraSpaces();

    [GeneratedRegex(@"[\p{L}\p{N}]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"£\s*(\d+)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Pounds();
}

/// <summary>
/// Checks a fact the AI picked out against the brief. A value passes only when every word of it is in the brief, so a
/// small model can't add a referee, a price or an opponent that nobody mentioned.
/// </summary>
internal sealed class BriefFacts(string brief)
{
    /// <summary>Words the AI may add around the facts without them counting as new facts.</summary>
    private static readonly string[] JoiningWords = ["silverbridge", "harps", "v", "the", "at", "in", "on", "a", "per", "pounds"];

    private readonly HashSet<string> _known = [.. DraftText.Words(brief), .. JoiningWords];

    public string Brief { get; } = brief;

    public bool Contains(string value)
    {
        string[] words = DraftText.Words(value);
        return words.Length > 0 && words.All(_known.Contains);
    }

    /// <summary>The value with its first letter in capitals, or null when it isn't in the brief.</summary>
    public string? Checked(string value) =>
        Contains(value) ? $"{char.ToUpperInvariant(value.Trim()[0])}{value.Trim()[1..]}" : null;
}
