using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.UnitTests;

public sealed class DrillDiagramTests
{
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
