using System.Text.Json;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

/// <summary>
/// A drill drawn on a pitch, as one or more steps. Positions are percentages of the pitch's width and height, so a
/// drill can move between pitch types. A token keeps its ID from step to step, which is how it is animated.
/// </summary>
public sealed record DrillDiagram(PitchType Pitch, IReadOnlyList<DrillStep> Steps)
{
    public const int MaxSteps = 12;
    public const int MaxTokensPerStep = 60;
    public const int MaxLinesPerStep = 40;
    public const int MaxNoteLength = 500;
    public const int MaxLabelLength = 3;

    private const int MaxIdLength = 20;

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Checks everything, because the diagram arrives as JSON drawn in the browser.</summary>
    public bool IsValid() =>
        Enum.IsDefined(Pitch) && Steps is { Count: > 0 and <= MaxSteps } && Steps.All(IsValid);

    public string ToJson() => JsonSerializer.Serialize(this, _jsonOptions);

    public static DrillDiagram FromJson(string json) => JsonSerializer.Deserialize<DrillDiagram>(json, _jsonOptions)!;

    private static bool IsValid(DrillStep step) =>
        step is { Tokens.Count: <= MaxTokensPerStep, Lines.Count: <= MaxLinesPerStep } &&
        (step.Note?.Length ?? 0) <= MaxNoteLength &&
        step.Tokens.All(IsValid) &&
        step.Tokens.DistinctBy(token => token.Id).Count() == step.Tokens.Count &&
        step.Lines.All(IsValid);

    private static bool IsValid(DrillToken token) =>
        token is { Id.Length: > 0 and <= MaxIdLength } &&
        Enum.IsDefined(token.Kind) &&
        (token.Label?.Length ?? 0) <= MaxLabelLength &&
        (token.Colour is not { } colour || token.Kind == TokenKind.Cone && Enum.IsDefined(colour)) &&
        IsOnPitch(token.X) && IsOnPitch(token.Y);

    private static bool IsValid(DrillLine line) =>
        line is not null &&
        Enum.IsDefined(line.Kind) &&
        IsOnPitch(line.X1) && IsOnPitch(line.Y1) && IsOnPitch(line.X2) && IsOnPitch(line.Y2);

    private static bool IsOnPitch(double percentage) => percentage is >= 0 and <= 100;
}
