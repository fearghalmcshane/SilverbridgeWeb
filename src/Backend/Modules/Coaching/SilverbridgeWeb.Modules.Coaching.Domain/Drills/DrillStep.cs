using System.Text.Json.Serialization;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public sealed record DrillStep(string? Note, IReadOnlyList<DrillToken> Tokens, IReadOnlyList<DrillLine> Lines);

public sealed record DrillToken(string Id, TokenKind Kind, string? Label, double X, double Y);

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

[JsonConverter(typeof(JsonStringEnumConverter<LineKind>))]
public enum LineKind
{
    Run = 0,
    Pass = 1,
    Solo = 2,
    Shot = 3
}
