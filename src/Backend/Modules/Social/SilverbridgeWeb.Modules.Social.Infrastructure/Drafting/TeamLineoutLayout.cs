using System.Globalization;
using System.Text.RegularExpressions;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// Lays out a team lineout: TEAM NEWS, the match details, the players in order, the subs, then the sign-off. A wrong or
/// missing name matters more here than anywhere, so any doubt fails the attempt.
/// </summary>
internal static partial class TeamLineoutLayout
{
    /// <returns>
    /// Null when there are no players, when a name isn't in the brief or comes twice, or when the brief numbers more
    /// players than the AI found: the attempt fails and is tried again.
    /// </returns>
    public static string? Build(LineoutFacts facts, string brief, SocialChannel channel)
    {
        var known = new BriefFacts(brief);
        string[] players = [.. facts.Players.Select(Name)];
        string[] subs = [.. facts.Subs.Select(Name)];
        string[] everyone = [.. players, .. subs];
        int[] numbers = [.. PlayerNumber().Matches(brief).Select(match => int.Parse(match.Groups[1].ValueSpan, CultureInfo.InvariantCulture))];

        if (players.Length == 0 ||
            !everyone.All(known.Contains) ||
            everyone.Distinct(StringComparer.OrdinalIgnoreCase).Count() != everyone.Length ||
            everyone.Length < numbers.Length)
        {
            return null;
        }

        // Only number the team when the brief does, and in the same way: a made-up jersey number is a wrong fact.
        bool isNumbered = numbers.Take(players.Length).SequenceEqual(Enumerable.Range(1, players.Length));
        IEnumerable<string> team = isNumbered ? players.Select((player, i) => $"{i + 1}. {player}") : players;

        var match = new UpcomingFacts(
            Teams: facts.Teams,
            Competition: facts.Competition,
            Date: facts.Date,
            Time: facts.Time,
            Place: facts.Place);

        return DraftText.Paragraphs(
            "TEAM NEWS",
            UpcomingPostLayout.Details(match, brief, isMatch: UpcomingPostLayout.NamesTeams(match, known)),
            string.Join('\n', team),
            subs.Length == 0 ? null : $"Subs: {string.Join(", ", subs)}",
            DraftText.WithoutEmojiOrHashtags(facts.Closing),
            DraftText.SignOff,
            DraftText.Hashtags(channel));
    }

    private static string Name(string player) => LeadingNumber().Replace(player, string.Empty).Trim();

    /// <summary>"1. Sean Murphy" or "1) Sean Murphy", but not "2.30pm" or "18 October".</summary>
    [GeneratedRegex(@"(?<![\d.:-])(\d{1,2})[.)]\s*(?=\p{Lu})", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlayerNumber();

    [GeneratedRegex(@"^\s*\d{1,2}[.)]?\s*", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LeadingNumber();
}
