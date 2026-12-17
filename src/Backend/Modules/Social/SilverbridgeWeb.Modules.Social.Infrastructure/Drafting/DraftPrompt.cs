using System.Text.RegularExpressions;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

internal enum BriefKind
{
    /// <summary>News, a celebration or anything else: written as a few sentences.</summary>
    General = 0,

    /// <summary>A fixture or an event: the AI picks out the facts and <see cref="UpcomingPostLayout"/> lays them out.</summary>
    Upcoming = 1,

    /// <summary>A death or funeral: a formal notice with no emoji or hashtags.</summary>
    SadNews = 2,

    /// <summary>A score: the AI picks out the teams and scores and <see cref="ResultPostLayout"/> lays them out.</summary>
    Result = 3,

    /// <summary>Something cancelled or postponed: plain, with no emoji or hashtags.</summary>
    CalledOff = 4
}

/// <summary>
/// What the AI is asked. Small models miss exceptions buried in long rules, so the code decides what kind of post a
/// brief needs and gives the AI only the instruction for that kind. The style follows the club PRO's own posts.
/// </summary>
internal static partial class DraftPrompt
{
    public const string System = """
        You write social media posts for Silverbridge Harps GFC (Silverbridge GFC, "the Bridge"), a GAA club in South Armagh. Write like the club PRO: a proud, warm club volunteer writing for members, parents and neighbours.

        Facts:
        - Use only facts given in the brief. Never invent or guess names, scores, dates, venues, times, prices, links, or what happened in a match.
        - Copy names, scores, dates and times exactly as written. GAA scores are written goals-points, for example 2-11.
        - Never write today, yesterday, tonight or tomorrow unless that exact word is in the brief.
        - Children's teams (under 18): never add a full name that is not in the brief.

        Style:
        - Short sentences and plain words. Irish and British spelling.
        - Praise only an achievement the brief describes. Never praise anyone in a notice, a fixture or an event.
        - State a defeat plainly and with pride in the effort. Respect the opposition.
        - Emoji only for good news, at the end of a sentence: 👏 💪 🙌 🎉 ✨ 💙💛. None for a cancellation, a delay or sad news.
        - Output only the post text. No introduction, headings, markdown, quotation marks around the post, placeholders or notes.
        """;

    private const string SadNews = """
        Write a notice of sad news, as the club would post it. Use no emoji, no hashtags and no exclamation marks.
        - First line: "Silverbridge GFC: " and the person's name as written in the brief, then " RIP". If the brief gives no name, leave this line out.
        - Then say everyone at Silverbridge GFC is deeply saddened by the passing of the person, and repeat what the brief says about them in its own words. Add no praise or detail.
        - Then the condolences and the funeral arrangements exactly as the brief gives them, if it does.
        - Keep any Irish blessing from the brief exactly as written.
        """;

    private const string CalledOff =
        "Write a short notice that something is cancelled or changed: 1 to 3 plain sentences that say only what the " +
        "brief says. Use no emoji, no hashtags and no exclamation marks.";

    private const string Upcoming = """
        Pick the facts out of the brief about something coming up, as JSON. Copy each fact from the brief word for word. Use an empty string for anything the brief does not say: most briefs leave some out.
        - title: the name of what is on, in 2 to 5 words, such as "Table quiz" or "Christmas primary disco".
        - teams: for a match, the two teams with "v" between them, named as in the brief, such as "Minors v Dromintee".
        - competition: the competition or round, such as "Championship quarter final".
        - date, time, referee, price: copied from the brief.
        - place: the ground, hall or town. Empty if the brief only says home or away.
        - closing: first, anything else the brief says that is not in the other fields, such as what the money is for, keeping every detail. Then a short invitation to come along or get behind the team. Do not repeat the teams, date, time or place. No praise. One emoji at most.
        """;

    private const string Result = """
        Pick the facts out of this match result, as JSON. Copy each fact from the brief word for word. Use an empty string for anything the brief does not say.
        - competition: the competition or grade, if given.
        - firstTeam and firstScore: the first team named and its score, such as "2-11".
        - secondTeam and secondScore: the other team and its score.
        - report: 1 to 3 short sentences for club members with the rest of the brief: how the game went, anyone it mentions, what is next. A win ends with "Well done lads!" or "Huge congratulations to the whole panel and management." A defeat is stated plainly, with pride in the effort. One or two emoji from 👏 💪 🙌, each after a full stop.
        """;

    private const string Check =
        "Check before you answer: every score, name, day, time and price in the brief is in the post, unchanged, and " +
        "nothing else was added.";

    public static BriefKind Classify(string brief)
    {
        if (SadWords().IsMatch(brief))
        {
            return BriefKind.SadNews;
        }

        if (Score().IsMatch(brief))
        {
            return BriefKind.Result;
        }

        if (CalledOffWords().IsMatch(brief))
        {
            return BriefKind.CalledOff;
        }

        // A time means something coming up.
        return Time().IsMatch(brief) ? BriefKind.Upcoming : BriefKind.General;
    }

    /// <summary>Whether the AI answers with JSON facts that the code lays out, rather than the post itself.</summary>
    public static bool IsLaidOut(BriefKind kind) => kind is BriefKind.Upcoming or BriefKind.Result;

    public static string User(BriefKind kind, SocialChannel channel, string brief)
    {
        string instruction = kind switch
        {
            BriefKind.SadNews => SadNews,
            BriefKind.Upcoming => Upcoming,
            BriefKind.Result => Result,
            BriefKind.CalledOff => CalledOff,
            _ => ChannelInstruction(channel)
        };

        string prompt = $"{instruction}\n\nBrief:\n{brief}";

        // The facts of a laid-out post are checked in code instead.
        return IsLaidOut(kind) ? prompt : $"{prompt}\n\n{Check}";
    }

    private static string ChannelInstruction(SocialChannel channel) => channel switch
    {
        SocialChannel.Instagram =>
            "Write an Instagram caption for a photo: 1 to 3 short sentences, up to 3 emoji, then up to 5 hashtags on a line of their own.",
        SocialChannel.WhatsApp =>
            "Write a WhatsApp message for the club group: 1 to 3 short sentences, up to 2 emoji and no hashtags.",
        _ => "Write a Facebook post: 2 to 4 short sentences. Up to 3 emoji. No hashtags."
    };

    [GeneratedRegex(
        @"\b(deaths?|died|dies|passed away|passing of|bereave\w*|funeral|condolences?|sympath\w*|rest in peace|r\.?i\.?p)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex SadWords();

    [GeneratedRegex(@"\b\d{1,2}-\d{1,2}\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Score();

    [GeneratedRegex(
        @"\b\d{1,2}([:.]\d{2})?\s?(am|pm)\b|\b\d{1,2}[:.]\d{2}\b|\bthrow-?in\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex Time();

    [GeneratedRegex(
        @"\b(cancel\w*|postpon\w*|called off|abandon\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex CalledOffWords();
}
