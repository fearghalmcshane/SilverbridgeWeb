using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>
/// Lays out a result the way the PRO does: RESULT, the competition, each team with its score, then the AI's short
/// report. The teams and scores must be in the brief, so a wrong score never reaches the draft.
/// </summary>
internal static class ResultPostLayout
{
    /// <returns>Null when a team or score is missing or isn't in the brief: the attempt fails and is tried again.</returns>
    public static string? Build(ResultFacts facts, string brief, SocialChannel channel)
    {
        var known = new BriefFacts(brief);
        string? firstTeam = known.Checked(facts.FirstTeam);
        string? secondTeam = known.Checked(facts.SecondTeam);
        string firstScore = facts.FirstScore.Trim();
        string secondScore = facts.SecondScore.Trim();

        if (firstTeam is null || secondTeam is null || !InBriefOrder(facts, known, DraftText.Scores(brief)))
        {
            return null;
        }

        string?[] heading = ["RESULT", known.Checked(facts.Competition), $"{firstTeam} {firstScore}", "v", $"{secondTeam} {secondScore}"];

        return DraftText.Paragraphs(
            string.Join('\n', heading.OfType<string>()),
            facts.Report.Replace("#", string.Empty, StringComparison.Ordinal),
            DraftText.Hashtags(channel));
    }

    /// <summary>
    /// Whether the scores follow each other in the brief, as first and second, and the teams come in the same order. A
    /// brief gives the scores in the order it names the teams, so this rejects a swapped or repeated score.
    /// </summary>
    private static bool InBriefOrder(ResultFacts facts, BriefFacts known, IReadOnlyList<string> scores)
    {
        bool scoresFollow = Enumerable.Range(0, Math.Max(scores.Count - 1, 0))
            .Any(i => scores[i] == facts.FirstScore.Trim() && scores[i + 1] == facts.SecondScore.Trim());

        // A team the brief doesn't name, such as "Silverbridge" for "We won", can't be out of order.
        int? first = known.PositionOf(facts.FirstTeam);
        int? second = known.PositionOf(facts.SecondTeam);

        return scoresFollow && (first is null || second is null || first < second);
    }
}
