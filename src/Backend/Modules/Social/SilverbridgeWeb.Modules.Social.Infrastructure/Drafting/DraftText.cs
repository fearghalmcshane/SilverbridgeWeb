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

    /// <summary>Links don't work in an Instagram caption, so a post there never has one.</summary>
    public static bool ShowsLinks(SocialChannel channel) => channel != SocialChannel.Instagram;

    /// <summary>Joins the parts of a post with blank lines, leaving out empty ones.</summary>
    public static string Paragraphs(params string?[] parts) =>
        string.Join("\n\n", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));

    /// <summary>Removes emoji (with their joiners and variation selectors) and hashtags, then tidies the spaces.</summary>
    public static string WithoutEmojiOrHashtags(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (Rune rune in Hashtag().Replace(text.ReplaceLineEndings("\n"), string.Empty).EnumerateRunes())
        {
            bool isEmoji = Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol
                || rune.Value is 0x200D or 0xFE0F or 0x20E3;
            if (!isEmoji)
            {
                builder.Append(rune);
            }
        }

        string tidied = SpacesAroundLineBreak().Replace(ExtraSpaces().Replace(builder.ToString(), " "), "\n");
        return ExtraBlankLines().Replace(tidied, "\n\n").Trim();
    }

    /// <summary>
    /// Lower-case words and numbers. A time such as "10.30am" stays one word, "7 pm" is read as "7pm", and "£5" or
    /// "5 pounds" as "5".
    /// </summary>
    public static string[] Words(string text)
    {
        string normalised = Pounds().Replace(text.ToLowerInvariant(), "$1");
        normalised = SpacedTime().Replace(normalised, "$1$2");
        normalised = PoundWord().Replace(normalised, " ");

        return [.. WordPattern().Matches(normalised).Select(match => match.Value)];
    }

    /// <summary>GAA scores such as 2-11, in the order they appear. Parts of dates such as 2026-12-18 are not scores.</summary>
    public static IReadOnlyList<string> Scores(string text) => [.. Score().Matches(text).Select(match => match.Value)];

    /// <summary>
    /// The draft without the lines that a second language shouldn't repeat: the sign-off, which is Irish already, and
    /// the hashtags.
    /// </summary>
    public static string WithoutEnding(string draft) => string.Join(
        '\n',
        draft.ReplaceLineEndings("\n").Split('\n').Where(line => line.Trim() != SignOff && !line.TrimStart().StartsWith('#'))).Trim();

    /// <summary>
    /// Whether a translation can be trusted with the facts: the same numbers, each as often as in the English, no
    /// score turned around, and every numbered player's line unchanged. The order may differ, as it does between languages.
    /// </summary>
    public static bool KeepsTheFacts(string english, string irish)
    {
        HashSet<string> irishLines = [.. irish.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim())];

        return Numbers(english).Order(StringComparer.Ordinal).SequenceEqual(Numbers(irish).Order(StringComparer.Ordinal)) &&
            Scores(irish).All(Scores(english).Contains) &&
            PlayerLine().Matches(english).All(line => irishLines.Contains(line.Value.Trim()));
    }

    /// <summary>Whether every number in the draft is in the notes. A made-up year, score or time is the easiest mistake to miss.</summary>
    public static bool HasOnlyNumbersFrom(string notes, string draft)
    {
        HashSet<string> known = [.. Numbers(notes)];
        return Numbers(draft).All(known.Contains);
    }

    private static IEnumerable<string> Numbers(string text) => Number().Matches(text).Select(match => match.Value);

    [GeneratedRegex(@"^\d{1,2}\. .+$", RegexOptions.CultureInvariant | RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlayerLine();

    [GeneratedRegex(@"[0-9]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Number();

    [GeneratedRegex(@"#\w+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Hashtag();

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ExtraSpaces();

    [GeneratedRegex(@"[ \t]*\n[ \t]*", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SpacesAroundLineBreak();

    [GeneratedRegex(@"\n{3,}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ExtraBlankLines();

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:[.:]\p{N}+\p{L}*)?", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"(\d)\s+(am|pm)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SpacedTime();

    [GeneratedRegex(@"\bpounds?\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PoundWord();

    [GeneratedRegex(@"(?<![\d-])\d{1,2}-\d{1,2}(?![\d-])", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Score();

    [GeneratedRegex(@"£\s*(\d+)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Pounds();
}

/// <summary>
/// Checks a fact the AI picked out against the brief, so a small model can't add a referee, a price or an opponent that
/// nobody mentioned. Every word must be in the brief, and every number must have the same neighbours there: with
/// "Sunday 12 October at 10.30am", neither "12.30am" nor "Sunday 10 October" passes.
/// </summary>
internal sealed class BriefFacts
{
    /// <summary>Words the AI may add around the facts without them counting as new facts.</summary>
    private static readonly string[] JoiningWords = ["silverbridge", "harps", "v", "the", "at", "in", "on", "a", "per"];

    private readonly string[] _words;
    private readonly HashSet<string> _known;
    private readonly HashSet<(string, string)> _pairs;

    public BriefFacts(string brief)
    {
        _words = DraftText.Words(brief);
        _known = [.. _words, .. JoiningWords];
        _pairs = [.. _words.Zip(_words.Skip(1))];
    }

    public bool Contains(string value)
    {
        string[] words = DraftText.Words(value);
        if (words.Length == 0 || !words.All(_known.Contains))
        {
            return false;
        }

        for (int i = 0; i < words.Length; i++)
        {
            bool isNumber = words[i].Any(char.IsAsciiDigit);
            if (isNumber && (i > 0 && !_pairs.Contains((words[i - 1], words[i])) ||
                             i < words.Length - 1 && !_pairs.Contains((words[i], words[i + 1]))))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Where the value's first word that the brief names comes in the brief, or null if none does.</summary>
    public int? PositionOf(string value)
    {
        string? first = DraftText.Words(value).FirstOrDefault(word => Array.IndexOf(_words, word) >= 0 && !JoiningWords.Contains(word));
        return first is null ? null : Array.IndexOf(_words, first);
    }

    /// <summary>The value with its first letter in capitals, or null when it isn't in the brief.</summary>
    public string? Checked(string value) =>
        Contains(value) ? $"{char.ToUpperInvariant(value.Trim()[0])}{value.Trim()[1..]}" : null;
}
