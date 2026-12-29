using System.Text.Json.Serialization;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public sealed record DrillStep(string? Note, IReadOnlyList<DrillToken> Tokens, IReadOnlyList<DrillLine> Lines);

/// <param name="Colour">Only for cones. An orange cone, or one drawn before cones had colours, may leave it out.</param>
public sealed record DrillToken(string Id, TokenKind Kind, string? Label, double X, double Y, ConeColour? Colour = null);

public sealed record DrillLine(LineKind Kind, double X1, double Y1, double X2, double Y2);

[JsonConverter(typeof(JsonStringEnumConverter<PitchType>))]
public enum PitchType
{
    Full = 0,
    Half = 1,
    Grid = 2
}

[JsonConverter(typeof(JsonStringEnumConverter<TokenKind>))]
public enum TokenKind
{
    Player = 0,
    Opponent = 1,
    Coach = 2,
    Ball = 3,
    Cone = 4,
    Goal = 5
}

/// <summary>There is no green, because it can't be seen on the pitch.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ConeColour>))]
public enum ConeColour
{
    Orange = 0,
    Yellow = 1,
    Red = 2,
    Blue = 3,
    White = 4
}

[JsonConverter(typeof(JsonStringEnumConverter<LineKind>))]
public enum LineKind
{
    Run = 0,
    Pass = 1,
    Solo = 2,
    Shot = 3
}
