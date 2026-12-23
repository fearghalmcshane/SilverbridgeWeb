using System.Text.RegularExpressions;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// Lays out a fixture or an event the way the PRO does: a heading, one emoji line per detail, then a friendly closing.
/// Only details found in the brief are kept (see <see cref="BriefFacts"/>).
/// </summary>
internal static partial class UpcomingPostLayout
{
    public static string Build(UpcomingFacts facts, string brief, SocialPostType type, SocialChannel channel)
    {
        bool isMatch = type == SocialPostType.Fixture && NamesTeams(facts, new BriefFacts(brief));

        return DraftText.Paragraphs(
            isMatch ? "FIXTURE" : DraftText.WithoutEmojiOrHashtags(facts.Title).ToUpperInvariant(),
            Details(facts, brief, isMatch),
            DraftText.WithoutEmojiOrHashtags(facts.Closing),
            isMatch ? DraftText.SignOff : null,
            DraftText.Hashtags(channel));
    }

    /// <summary>Whether the AI found two teams, and both are in the brief.</summary>
    public static bool NamesTeams(UpcomingFacts facts, BriefFacts known) => Teams().IsMatch(facts.Teams) && known.Contains(facts.Teams);

    /// <summary>One emoji line for each detail that is in the brief.</summary>
    public static string Details(UpcomingFacts facts, string brief, bool isMatch)
    {
        var known = new BriefFacts(brief);
        string? time = facts.Time.Any(char.IsAsciiDigit) ? known.Checked(facts.Time) : null;

        string?[] details =
        [
            isMatch ? Line("🏆", known.Checked(facts.Competition)) : null,
            isMatch ? Line("🏐", known.Checked(facts.Teams)) : null,
            Line("📅", known.Checked(facts.Date)),
            isMatch ? Line("⏱️", ThrowIn(time)) : Line("🕒", time),
            Line("📍", known.Checked(facts.Place) ?? HomeOrAway(brief, isMatch)),
            Referee().IsMatch(brief) ? Line("👤 Referee:", known.Checked(facts.Referee)) : null,
            facts.Price.Any(char.IsAsciiDigit) ? Line("🎟️", known.Checked(facts.Price)) : null
        ];

        return string.Join('\n', details.OfType<string>());
    }

    private static string? Line(string emoji, string? value) => value is null ? null : $"{emoji} {value}";

    private static string? ThrowIn(string? time) =>
        time is null || time.Contains("throw", StringComparison.OrdinalIgnoreCase) ? time : $"Throw-in {time}";

    private static string? HomeOrAway(string brief, bool isMatch)
    {
        if (!isMatch)
        {
            return null;
        }

        if (Away().IsMatch(brief))
        {
            return "Away";
        }

        return Home().IsMatch(brief) ? "Home" : null;
    }

    [GeneratedRegex(@"\S\s+v\s+\S", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Teams();

    [GeneratedRegex(@"\baway\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Away();

    [GeneratedRegex(@"\bhome\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Home();

    [GeneratedRegex(@"\bref(eree)?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Referee();
}
