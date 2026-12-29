using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.UnitTests;

public sealed class DrillDiagramTests
{
    [Theory]
    [InlineData(TokenKind.Cone, ConeColour.Blue, true)]
    [InlineData(TokenKind.Cone, (ConeColour)9, false)]
    [InlineData(TokenKind.Player, ConeColour.Blue, false)]
    public void Colour_IsOnlyForCones(TokenKind kind, ConeColour colour, bool isValid)
    {
        DrillDiagram diagram = With(new DrillToken("a", kind, null, 10, 20, colour), new DrillLine(LineKind.Run, 10, 20, 30, 40));

        Assert.Equal(isValid, diagram.IsValid());
        Assert.Equal(colour, DrillDiagram.FromJson(diagram.ToJson()).Steps[0].Tokens[0].Colour);
    }

    [Fact]
    public void Json_FromBeforeConesHadColoursStillLoads()
    {
        var diagram = DrillDiagram.FromJson("""{"pitch":"Half","steps":[{"note":null,"tokens":[{"id":"a","kind":"Cone","label":null,"x":1,"y":2}],"lines":[]}]}""");

        Assert.True(diagram.IsValid());
        Assert.Null(diagram.Steps[0].Tokens[0].Colour);
    }

    [Fact]
    public void Json_SurvivesTheRoundTrip()
    {
        DrillDiagram diagram = With(new DrillToken("a", TokenKind.Player, "9", 10.5, 20), new DrillLine(LineKind.Solo, 10.5, 20, 30, 40));

        string json = diagram.ToJson();

        Assert.Contains("\"kind\":\"Player\"", json, StringComparison.Ordinal);
        Assert.Equal(json, DrillDiagram.FromJson(json).ToJson());
        Assert.True(diagram.IsValid());
    }

    [Theory]
    [InlineData("""{"pitch":"Full","steps":null}""")]
    [InlineData("""{"pitch":"Full","steps":[]}""")]
    [InlineData("""{"pitch":"Full","steps":[null]}""")]
    [InlineData("""{"pitch":9,"steps":[{"tokens":[],"lines":[]}]}""")]
    [InlineData("""{"pitch":"Full","steps":[{"tokens":null,"lines":[]}]}""")]
    [InlineData("""{"pitch":"Full","steps":[{"tokens":[],"lines":[null]}]}""")]
    [InlineData("""{"pitch":"Full","steps":[{"tokens":[{"id":"a","kind":"Ball","x":101,"y":5}],"lines":[]}]}""")]
    [InlineData("""{"pitch":"Full","steps":[{"tokens":[{"id":"a","kind":"Ball","label":"long","x":1,"y":5}],"lines":[]}]}""")]
    [InlineData("""{"pitch":"Full","steps":[{"tokens":[{"id":"a","kind":"Ball","x":1,"y":5},{"id":"a","kind":"Cone","x":1,"y":5}],"lines":[]}]}""")]
    public void IsValid_RefusesWhatTheBuilderCannotDraw(string json)
    {
        Assert.False(DrillDiagram.FromJson(json).IsValid());
    }

    [Fact]
    public void IsValid_LimitsTheSize()
    {
        var step = new DrillStep(null, [], []);

        Assert.True(new DrillDiagram(PitchType.Half, [.. Enumerable.Repeat(step, DrillDiagram.MaxSteps)]).IsValid());
        Assert.False(new DrillDiagram(PitchType.Half, [.. Enumerable.Repeat(step, DrillDiagram.MaxSteps + 1)]).IsValid());
    }

    private static DrillDiagram With(DrillToken token, DrillLine line) =>
        new(PitchType.Full, [new DrillStep("Go", [token], [line])]);
}
