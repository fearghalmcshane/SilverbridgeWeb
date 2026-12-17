using System.Text.RegularExpressions;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// Lays out a result the way the PRO does: RESULT, the competition, each team with its score, then the AI's short
/// report. The teams and scores must be in the brief, so a wrong score never reaches the draft.
/// </summary>
internal static partial class ResultPostLayout
{
    /// <returns>Null when a team or score is missing or isn't in the brief: the attempt fails and is tried again.</returns>
    public static string? Build(ResultFacts facts, string brief, SocialChannel channel)
    {
        var known = new BriefFacts(brief);
        HashSet<string> scores = [.. Score().Matches(brief).Select(match => match.Value)];

        string? firstTeam = known.Checked(facts.FirstTeam);
        string? secondTeam = known.Checked(facts.SecondTeam);
        string firstScore = facts.FirstScore.Trim();
        string secondScore = facts.SecondScore.Trim();

        if (firstTeam is null || secondTeam is null || !scores.Contains(firstScore) || !scores.Contains(secondScore))
        {
            return null;
        }

        string?[] heading = ["RESULT", known.Checked(facts.Competition), $"{firstTeam} {firstScore}", "v", $"{secondTeam} {secondScore}"];

        return DraftText.Paragraphs(
            string.Join('\n', heading.OfType<string>()),
            facts.Report.Replace("#", string.Empty, StringComparison.Ordinal),
            DraftText.Hashtags(channel));
    }

    [GeneratedRegex(@"\b\d{1,2}-\d{1,2}\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Score();
}
