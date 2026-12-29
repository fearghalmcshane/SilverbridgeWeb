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
    /// Null when there are no players, when a full name isn't in the brief, is on the wrong side of its "Subs" heading or
    /// comes twice, or when a numbered player is missing: the attempt fails and is tried again.
    /// </returns>
    public static string? Build(LineoutFacts facts, string brief, SocialChannel channel)
    {
        var known = new BriefFacts(brief);
        string[] players = [.. facts.Players.Select(Name)];
        string[] subs = [.. facts.Subs.Select(Name)];
        string[] everyone = [.. players, .. subs];
        Match subsHeading = SubsHeading().Match(brief);
        int? subsStart = subsHeading.Success ? subsHeading.Index : null;
        List<(int Number, int NameStart)> numbered = NumberedPlayers(brief);

        if (players.Length == 0 ||
            !players.All(player => PositionsOf(player, brief).Any(position => subsStart is null || position < subsStart)) ||
            !subs.All(sub => PositionsOf(sub, brief).Any(position => subsStart is null || position > subsStart)) ||
            everyone.Distinct(StringComparer.OrdinalIgnoreCase).Count() != everyone.Length ||
            numbered.Count == 0 && everyone.Length < PlayerNumber().Count(brief))
        {
            return null;
        }

        // Only number the team when the brief does, with the brief's own numbers: a wrong jersey number is a wrong fact.
        IEnumerable<string> team = players;
        if (numbered.Count > 0)
        {
            var byPosition = everyone
                .SelectMany(name => PositionsOf(name, brief), (name, position) => (name, position))
                .DistinctBy(found => found.position)
                .ToDictionary(found => found.position, found => found.name);
            (int Number, string? Name)[] roster =
                [.. numbered.Select(entry => (entry.Number, byPosition.GetValueOrDefault(entry.NameStart)))];
            (int Number, string? Name)[] starters =
                [.. roster.Where(entry => players.Contains(entry.Name, StringComparer.OrdinalIgnoreCase))];

            if (roster.Any(entry => entry.Name is null) || starters.Length != players.Length)
            {
                return null;
            }

            team = starters.Select(entry => $"{entry.Number}. {entry.Name}");
        }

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

    /// <summary>The list that starts at number 1 and counts up. Other numbers, such as "at 7. Best of luck", aren't players.</summary>
    private static List<(int Number, int NameStart)> NumberedPlayers(string brief)
    {
        List<(int Number, int NameStart)> numbered = [];
        foreach (Match match in PlayerNumber().Matches(brief))
        {
            int number = int.Parse(match.Groups[1].ValueSpan, CultureInfo.InvariantCulture);
            if (numbered.Count == 0 ? number == 1 : number > numbered[^1].Number)
            {
                numbered.Add((number, match.Index + match.Length));
            }
        }

        return numbered;
    }

    /// <summary>
    /// Where the brief has the full name. "Sean Kelly" isn't in "Sean Murphy, Pat Kelly", and "Sean" isn't the full name
    /// in "Sean Murphy".
    /// </summary>
    private static int[] PositionsOf(string name, string brief)
    {
        if (name.Length == 0)
        {
            return [];
        }

        string words = string.Join(@"[ \t]+", WithPlainApostrophes(name).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape));

        return
        [
            .. Regex.Matches(
                WithPlainApostrophes(brief),
                $@"(?<![\p{{L}}\p{{N}}])(?i:{words})(?![\p{{L}}\p{{N}}'-])(?![ \t]+(?!(?i:subs|substitutes)\b)\p{{Lu}}\p{{Ll}})",
                RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1)).Select(match => match.Index)
        ];
    }

    private static string WithPlainApostrophes(string text) => text.Replace('’', '\'');

    /// <summary>"Subs:" or "Subs" at the end of a line, but not "the team and subs for Wednesday".</summary>
    [GeneratedRegex(@"\b(?:subs|substitutes)\b[ \t]*(?:[:–-]|\r?$)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SubsHeading();

    /// <summary>"1. Sean Murphy" or "1) Sean Murphy", but not "2.30pm" or "18 October".</summary>
    [GeneratedRegex(@"(?<![\d.:-])(\d{1,2})[.)]\s*(?=\p{Lu})", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlayerNumber();

    [GeneratedRegex(@"^\s*\d{1,2}[.)]?\s*", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LeadingNumber();
}
