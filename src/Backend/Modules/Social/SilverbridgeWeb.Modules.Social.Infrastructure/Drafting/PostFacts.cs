using System.Text.Json;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>The facts the AI picks out of a brief about something coming up. Empty when the brief doesn't say.</summary>
internal sealed record UpcomingFacts(
    string Title = "",
    string Teams = "",
    string Competition = "",
    string Date = "",
    string Time = "",
    string Place = "",
    string Referee = "",
    string Price = "",
    string Closing = "")
{
    public static JsonElement Schema { get; } = PostFacts.SchemaFor(
        "title", "teams", "competition", "date", "time", "place", "referee", "price", "closing");
}

/// <summary>The facts the AI picks out of a match result, and its short report. Empty when the brief doesn't say.</summary>
internal sealed record ResultFacts(
    string Competition = "",
    string FirstTeam = "",
    string FirstScore = "",
    string SecondTeam = "",
    string SecondScore = "",
    string Report = "")
{
    public static JsonElement Schema { get; } = PostFacts.SchemaFor(
        "competition", "firstTeam", "firstScore", "secondTeam", "secondScore", "report");
}

internal static class PostFacts
{
    /// <summary>An object of strings: every field required and nothing else allowed, as strict structured output needs.</summary>
    public static JsonElement SchemaFor(params string[] fields) => JsonSerializer.SerializeToElement(new
    {
        type = "object",
        properties = fields.ToDictionary(field => field, _ => new { type = "string" }),
        required = fields,
        additionalProperties = false
    });
}
