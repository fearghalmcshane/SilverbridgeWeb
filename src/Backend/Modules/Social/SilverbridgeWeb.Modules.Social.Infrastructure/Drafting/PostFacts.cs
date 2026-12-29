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
        ["title", "teams", "competition", "date", "time", "place", "referee", "price", "closing"]);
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
        ["competition", "firstTeam", "firstScore", "secondTeam", "secondScore", "report"]);
}

/// <summary>The team lineout the AI picks out of a brief. Empty when the brief doesn't say.</summary>
internal sealed record LineoutFacts(
    string Teams = "",
    string Competition = "",
    string Date = "",
    string Time = "",
    string Place = "",
    string Closing = "")
{
    public IReadOnlyList<string> Players { get; init; } = [];

    public IReadOnlyList<string> Subs { get; init; } = [];

    public static JsonElement Schema { get; } = PostFacts.SchemaFor(
        ["teams", "competition", "date", "time", "place", "closing"],
        lists: ["players", "subs"]);
}

internal static class PostFacts
{
    /// <summary>An object of strings and lists of strings: every field required and nothing else allowed, as strict structured output needs.</summary>
    public static JsonElement SchemaFor(string[] fields, string[]? lists = null)
    {
        string[] listFields = lists ?? [];

        return JsonSerializer.SerializeToElement(new
        {
            type = "object",
            properties = fields.Select(field => (Field: field, Schema: (object)new { type = "string" }))
                .Concat(listFields.Select(field => (Field: field, Schema: (object)new { type = "array", items = new { type = "string" } })))
                .ToDictionary(property => property.Field, property => property.Schema),
            required = fields.Concat(listFields),
            additionalProperties = false
        });
    }
}
