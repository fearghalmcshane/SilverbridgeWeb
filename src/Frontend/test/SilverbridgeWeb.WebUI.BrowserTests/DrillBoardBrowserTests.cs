using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using Xunit;

namespace SilverbridgeWeb.WebUI.BrowserTests;

[Collection(HarnessCollection.Name)]
public sealed class DrillBoardBrowserTests(HarnessFixture harness) : PageTest
{
    private ILocator Pitch => Page.Locator("svg.drill-board__pitch");

    [Fact]
    public async Task MouseDrawing_CarriesPlayersIntoTheNextStep()
    {
        await OpenAsync();
        await ClickPitchAsync(20, 50);
        await ToolAsync("Ball");
        await ClickPitchAsync(23, 58);
        await ToolAsync("Run");
        await DragPitchAsync(20, 50, 60, 30);
        await ToolAsync("Pass");
        await DragPitchAsync(20, 50, 80, 70);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add step" }).ClickAsync();

        JsonElement steps = (await ReadAsync()).GetProperty("steps");

        steps.GetArrayLength().Should().Be(2);
        steps[0].GetProperty("lines").GetArrayLength().Should().Be(2);
        steps[1].GetProperty("lines").GetArrayLength().Should().Be(0);
        Position(steps[1], 0).Should().Match<(double X, double Y)>(p => Near(p.X, 60) && Near(p.Y, 30), "the runner is at the end of the run");
        Position(steps[1], 1).Should().Match<(double X, double Y)>(p => Near(p.X, 80) && Near(p.Y, 70), "the ball was passed");
        (await Page.EvaluateAsync<int>("window.changes")).Should().Be(1, "the page only has to know that there are unsaved changes");
    }

    [Fact]
    public async Task DraggingAPlayer_MovesThemAndCanBeUndone()
    {
        await OpenAsync();
        await ClickPitchAsync(30, 40);
        await DragPitchAsync(30, 40, 70, 60);
        Position((await ReadAsync()).GetProperty("steps")[0], 0).X.Should().BeApproximately(70, 1.5);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        Position((await ReadAsync()).GetProperty("steps")[0], 0).X.Should().BeApproximately(30, 1.5);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        (await ReadAsync()).ValueKind.Should().Be(JsonValueKind.Null, "nothing is drawn");
    }

    [Fact]
    public async Task DraggingALine_MovesBothEndsAndCanBeUndone()
    {
        await OpenAsync();
        await ToolAsync("Run");
        await DragPitchAsync(20, 30, 60, 30);
        await ToolAsync("Move");
        await DragPitchAsync(40, 30, 50, 60);
        Ends(await ReadAsync()).Should().Match<(double X1, double Y1, double X2, double Y2)>(
            line => Near(line.X1, 30) && Near(line.Y1, 60) && Near(line.X2, 70) && Near(line.Y2, 60));

        await DragPitchAsync(50, 60, 95, 60);
        Ends(await ReadAsync()).Should().Match<(double X1, double Y1, double X2, double Y2)>(
            line => Near(line.X1, 60) && Near(line.X2, 100), "it stops at the edge without changing length");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        Ends(await ReadAsync()).X1.Should().BeApproximately(20, 1.5);

        static (double X1, double Y1, double X2, double Y2) Ends(JsonElement diagram)
        {
            JsonElement line = diagram.GetProperty("steps")[0].GetProperty("lines")[0];
            return (line.GetProperty("x1").GetDouble(), line.GetProperty("y1").GetDouble(),
                line.GetProperty("x2").GetDouble(), line.GetProperty("y2").GetDouble());
        }
    }

    [Fact]
    public async Task ConeColour_IsChosenBeforePlacingOrByTappingACone()
    {
        await OpenAsync();
        ILocator colours = Page.GetByRole(AriaRole.Group, new() { Name = "Cone colour" });
        await Expect(colours).ToBeHiddenAsync();

        await ToolAsync("Cone");
        await ClickPitchAsync(20, 40);
        await ToolAsync("Blue");
        await ClickPitchAsync(50, 40);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add step" }).ClickAsync();
        (await ColoursAsync(0)).Should().Equal(["Orange", "Blue"], "choosing blue is for the next cone, not the last one");

        await ToolAsync("Move");
        await Expect(colours).ToBeHiddenAsync();
        await ClickPitchAsync(20, 40);
        await ToolAsync("Red");
        (await ColoursAsync(0)).Should().Equal("Red", "Blue");
        (await ColoursAsync(1)).Should().Equal(["Red", "Blue"], "a cone keeps its colour for the whole drill");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Undo" }).ClickAsync();
        (await ColoursAsync(0)).Should().Equal("Orange", "Blue");

        async Task<IEnumerable<string?>> ColoursAsync(int step) =>
            (await ReadAsync()).GetProperty("steps")[step].GetProperty("tokens").EnumerateArray()
                .Select(token => token.GetProperty("colour").GetString()).ToArray();
    }

    [Fact]
    public async Task Viewer_DescribesConesByColour()
    {
        await OpenAsync("view", """
            {"pitch":"Half","steps":[{"note":null,"lines":[],"tokens":[
              {"id":"a","kind":"Player","label":"1","x":10,"y":50},
              {"id":"b","kind":"Cone","label":null,"x":20,"y":50},
              {"id":"c","kind":"Cone","label":null,"x":30,"y":50,"colour":"Orange"},
              {"id":"d","kind":"Cone","label":null,"x":40,"y":50,"colour":"Blue"}]}]}
            """);

        await Expect(Page.GetByRole(AriaRole.Img, new() { Name = "Shows 1 player, 2 orange cones, 1 blue cone." })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Print_ShowsEveryStepInInkWithALetterForEachConeColour()
    {
        await OpenAsync("print", """
            {"pitch":"Half","steps":[
              {"note":"Start","lines":[{"kind":"Pass","x1":10,"y1":50,"x2":40,"y2":50}],"tokens":[
                {"id":"a","kind":"Player","label":"1","x":10,"y":50},
                {"id":"b","kind":"Cone","label":null,"x":20,"y":50},
                {"id":"c","kind":"Cone","label":null,"x":40,"y":50,"colour":"Blue"}]},
              {"note":null,"lines":[],"tokens":[{"id":"a","kind":"Player","label":"1","x":40,"y":50}]}]}
            """);

        await Expect(Page.Locator("figure")).ToHaveCountAsync(2);
        await Expect(Page.Locator("figcaption")).ToHaveTextAsync(["Step 1: Start", "Step 2"]);
        await Expect(Page.Locator("figure").First.Locator("text")).ToHaveTextAsync(["1", "O", "B"]);
        await Expect(Page.GetByRole(AriaRole.List, new() { Name = "Key" }).GetByRole(AriaRole.Listitem))
            .ToHaveTextAsync([new Regex("Player$"), new Regex("Orange cone$"), new Regex("Blue cone$"), new Regex("Pass$")]);
        (await Page.Locator("figure svg [fill='#2f6d3c'], figure svg [stroke='#ffe066']").CountAsync()).Should().Be(0, "green and yellow don't print well");
        await Expect(Page.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task KeyboardAlone_CanPlaceMoveJoinAndDelete()
    {
        await OpenAsync();
        await ToolAsync("Player");
        await Page.Keyboard.PressAsync("Tab");
        while (!await Pitch.EvaluateAsync<bool>("element => element === document.activeElement"))
        {
            await Page.Keyboard.PressAsync("Tab");
        }

        await Page.Keyboard.PressAsync("Enter");
        await Page.Keyboard.PressAsync("Shift+ArrowRight");
        await Page.Keyboard.PressAsync("Shift+ArrowRight");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Placed player 2.");

        JsonElement step = (await ReadAsync()).GetProperty("steps")[0];
        Position(step, 0).Should().Be((50, 50));
        Position(step, 1).Should().Be((70, 50));

        await Page.Keyboard.PressAsync("Delete");
        (await ReadAsync()).GetProperty("steps")[0].GetProperty("tokens").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task Viewer_PlaysToTheLastStepAndShowsTextSafely()
    {
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await OpenAsync("view", """
            {"pitch":"Full","steps":[
              {"note":"<img src=x onerror=window.hacked=1>","tokens":[{"id":"a","kind":"Player","label":"<b>","x":10,"y":50}],"lines":[{"kind":"Solo","x1":10,"y1":50,"x2":40,"y2":50}]},
              {"note":"Finish","tokens":[{"id":"a","kind":"Player","label":"9","x":40,"y":50}],"lines":[]}]}
            """);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true }).ClickAsync();

        await Expect(Page.GetByText("Step 2 of 2")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Play", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.Locator("ol li").First).ToHaveTextAsync("<img src=x onerror=window.hacked=1>");
        (await Page.EvaluateAsync<bool>("window.hacked === undefined")).Should().BeTrue();
    }

    [Fact]
    public async Task Editor_FitsASmallPhone()
    {
        await Page.SetViewportSizeAsync(320, 640);
        await OpenAsync();

        (await Page.EvaluateAsync<int>("document.documentElement.scrollWidth")).Should().BeLessThanOrEqualTo(320);
        (await Pitch.BoundingBoxAsync())!.Width.Should().BeGreaterThan(250);
    }

    private async Task OpenAsync(string mode = "edit", string diagram = "null")
    {
        await Page.GotoAsync($"{harness.Address}/drill-board");
        await Page.EvaluateAsync("([mode, diagram]) => window.start(mode, JSON.parse(diagram))", new[] { mode, diagram });
    }

    private Task ToolAsync(string name) =>
        Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).ClickAsync();

    private async Task ClickPitchAsync(double x, double y)
    {
        (float left, float top) = await ToScreenAsync(x, y);
        await Page.Mouse.ClickAsync(left, top);
    }

    private async Task DragPitchAsync(double x1, double y1, double x2, double y2)
    {
        (float left, float top) = await ToScreenAsync(x1, y1);
        await Page.Mouse.MoveAsync(left, top);
        await Page.Mouse.DownAsync();
        (left, top) = await ToScreenAsync(x2, y2);
        await Page.Mouse.MoveAsync(left, top, new() { Steps = 5 });
        await Page.Mouse.UpAsync();
    }

    /// <summary>The browser's own coordinates for a place on the pitch, given in percentages like the drawing.</summary>
    private async Task<(float Left, float Top)> ToScreenAsync(double x, double y)
    {
        float[] point = await Pitch.EvaluateAsync<float[]>(
            """
            (svg, [x, y]) => {
                const pitch = svg.querySelector("rect:nth-of-type(2)");
                const point = new DOMPoint(pitch.width.baseVal.value * x / 100, pitch.height.baseVal.value * y / 100).matrixTransform(svg.getScreenCTM());
                return [point.x, point.y];
            }
            """,
            new[] { x, y });
        return (point[0], point[1]);
    }

    private async Task<JsonElement> ReadAsync() =>
        JsonElement.Parse(await Page.EvaluateAsync<string>("new TextDecoder().decode(window.board.getDiagram())"));

    private static (double X, double Y) Position(JsonElement step, int token)
    {
        JsonElement position = step.GetProperty("tokens")[token];
        return (position.GetProperty("x").GetDouble(), position.GetProperty("y").GetDouble());
    }

    private static bool Near(double actual, double expected) => Math.Abs(actual - expected) < 1.5;
}
