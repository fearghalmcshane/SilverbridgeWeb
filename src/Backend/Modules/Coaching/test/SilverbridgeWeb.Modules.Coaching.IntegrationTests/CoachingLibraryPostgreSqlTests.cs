using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SilverbridgeWeb.Modules.Coaching.IntegrationTests;

public sealed class CoachingLibraryPostgreSqlTests(CoachingHost host) : IClassFixture<CoachingHost>
{
    private const int Submit = 0;
    private const int Publish = 2;
    private const int Return = 3;
    private const int Archive = 4;

    [Fact]
    public async Task Drill_GoesFromDraftToTheLibrary()
    {
        string title = Unique("Third man run");
        Guid id = await CreateDrillAsync(host.Pat, title);

        Assert.Equal([title], await TitlesAsync(host.Pat, "drills", title, view: "Mine"));
        Assert.Empty(await TitlesAsync(host.Niamh, "drills", title));
        Assert.Empty(await TitlesAsync(host.Officer, "drills", title, view: "Review"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(host.Officer, $"/coaching/drills/{id}"));

        await ChangeStatusAsync(host.Pat, id, Submit, HttpStatusCode.NoContent);
        Assert.Equal([title], await TitlesAsync(host.Officer, "drills", title, view: "Review"));
        Assert.Empty(await TitlesAsync(host.Niamh, "drills", title, view: "Review"));

        await ChangeStatusAsync(host.Officer, id, Return, HttpStatusCode.NoContent, "Add a step");
        JsonElement returned = await GetAsync(host.Pat, $"/coaching/drills/{id}");
        Assert.Equal("Add a step", returned.GetProperty("publication").GetProperty("reviewNote").GetString());

        await ChangeStatusAsync(host.Pat, id, Submit, HttpStatusCode.NoContent);
        await ChangeStatusAsync(host.Officer, id, Publish, HttpStatusCode.NoContent);
        JsonElement published = await GetAsync(host.Niamh, $"/coaching/drills/{id}");
        Assert.False(published.GetProperty("publication").GetProperty("canEdit").GetBoolean());
        Assert.Equal(2, published.GetProperty("content").GetProperty("diagram").GetProperty("steps").GetArrayLength());
        Assert.Equal("Player", published.GetProperty("content").GetProperty("diagram").GetProperty("steps")[0]
            .GetProperty("tokens")[0].GetProperty("kind").GetString());

        JsonElement listed = Assert.Single((await ListAsync(host.Niamh, $"drills?search={Uri.EscapeDataString(title)}")).GetProperty("items").EnumerateArray());
        Assert.Equal(1, listed.GetProperty("diagram").GetProperty("steps").GetArrayLength());

        await ChangeStatusAsync(host.Officer, id, Archive, HttpStatusCode.NoContent);
        Assert.Empty(await TitlesAsync(host.Niamh, "drills", title));
        Assert.Equal([title], await TitlesAsync(host.Officer, "drills", title, view: "Archived"));
        Assert.Equal(HttpStatusCode.NoContent, (await host.Officer.DeleteAsync($"/coaching/drills/{id}", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Coach_CannotPublishTheirOwnDrillOrTouchSomeoneElses()
    {
        Guid id = await CreateDrillAsync(host.Pat, Unique("Private"));

        await ChangeStatusAsync(host.Pat, id, Publish, HttpStatusCode.BadRequest);
        using HttpResponseMessage edit = await host.Niamh.PutAsJsonAsync(
            $"/coaching/drills/{id}", new { content = Drill("Mine now"), version = 1 }, TestContext.Current.CancellationToken);
        using HttpResponseMessage delete = await host.Niamh.DeleteAsync($"/coaching/drills/{id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task Edit_FromAnOldVersionIsAConflict()
    {
        string title = Unique("Edited");
        Guid id = await CreateDrillAsync(host.Pat, title);
        object first = new { content = Drill(title, minAge: 6, maxAge: 8), version = 1 };

        Assert.Equal(HttpStatusCode.NoContent, (await host.Pat.PutAsJsonAsync($"/coaching/drills/{id}", first, TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.Pat.PutAsJsonAsync($"/coaching/drills/{id}", first, TestContext.Current.CancellationToken)).StatusCode);

        JsonElement audience = (await GetAsync(host.Pat, $"/coaching/drills/{id}")).GetProperty("content").GetProperty("audience");
        Assert.Equal(8, audience.GetProperty("maxAge").GetInt32());
    }

    [Fact]
    public async Task Filters_FindWhatSuitsATeam()
    {
        string unique = Unique("Speed");
        await PublishDrillAsync($"{unique} U16 boys", minAge: 14, maxAge: 16, group: 1, code: 1, focus: 1 | 2);
        await PublishDrillAsync($"{unique} U8", minAge: 6, maxAge: 8, group: 0, code: 0, focus: 1);

        Assert.Equal([$"{unique} U16 boys"], await TitlesAsync(host.Niamh, "drills", unique, "&age=15"));
        Assert.Equal([$"{unique} U8"], await TitlesAsync(host.Niamh, "drills", unique, "&age=8"));
        Assert.Equal([$"{unique} U8"], await TitlesAsync(host.Niamh, "drills", unique, "&group=2"));
        Assert.Equal([$"{unique} U8"], await TitlesAsync(host.Niamh, "drills", unique, "&code=2"));
        Assert.Equal([$"{unique} U16 boys"], await TitlesAsync(host.Niamh, "drills", unique, "&focus=2"));
        Assert.Equal(2, (await TitlesAsync(host.Niamh, "drills", unique, "&focus=1&section=1&setting=0")).Length);
        Assert.Empty(await TitlesAsync(host.Niamh, "drills", unique, "&section=0"));
    }

    [Fact]
    public async Task InvalidDrill_IsRefused()
    {
        using HttpResponseMessage noFocus = await host.Pat.PostAsJsonAsync(
            "/coaching/drills", Drill("No focus", focus: 0), TestContext.Current.CancellationToken);
        using HttpResponseMessage ages = await host.Pat.PostAsJsonAsync(
            "/coaching/drills", Drill("Ages", minAge: 12, maxAge: 8), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, noFocus.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ages.StatusCode);
    }

    [Fact]
    public async Task File_IsOnlyServedToPeopleWhoCanSeeTheResource()
    {
        byte[] pdf = "%PDF-1.7 nutrition"u8.ToArray();
        string title = Unique("Match day food");
        using var form = new MultipartFormDataContent();
        foreach ((string name, string value) in new[]
        {
            ("kind", "File"), ("title", title), ("summary", "What to eat"), ("category", "Nutrition"),
            ("code", "Any"), ("group", "Everyone"), ("minAge", "12"), ("maxAge", "21")
        })
        {
#pragma warning disable CA2000 // The form disposes its parts
            form.Add(new StringContent(value), name);
        }

        form.Add(new ByteArrayContent(pdf), "file", "food.pdf");
#pragma warning restore CA2000

        using HttpResponseMessage created = await host.Pat.PostAsync("/coaching/resources", form, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Guid id = await created.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        Assert.Equal(pdf, await host.Pat.GetByteArrayAsync($"/coaching/resources/{id}/file", TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(host.Niamh, $"/coaching/resources/{id}/file"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(host.Member, $"/coaching/resources/{id}/file"));
        Assert.Equal([title], await TitlesAsync(host.Pat, "resources", title, "&category=1", view: "Mine"));

        Assert.Equal(HttpStatusCode.NoContent, (await host.Pat.DeleteAsync($"/coaching/resources/{id}", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(host.Pat, $"/coaching/resources/{id}/file"));
    }

    [Fact]
    public async Task Members_HaveNoAccess()
    {
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(host.Member, "/coaching/drills"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusOfAsync(host.Member, "/coaching/resources"));
    }

    private static string Unique(string title) => $"{title} {Guid.NewGuid():N}";

    private static object Drill(string title, int minAge = 10, int maxAge = 14, int group = 0, int code = 1, int focus = 16) => new
    {
        title,
        summary = "Run off the shoulder",
        section = 1,
        setting = 0,
        focus,
        audience = new { code, group, minAge, maxAge },
        durationMinutes = 10,
        minPlayers = 6,
        diagram = new
        {
            pitch = "Half",
            steps = new[]
            {
                new { tokens = new[] { new { id = "a", kind = "Player", label = "1", x = 10.5, y = 20 } }, lines = Array.Empty<object>() },
                new { tokens = new[] { new { id = "a", kind = "Player", label = "1", x = 40.0, y = 20 } }, lines = Array.Empty<object>() }
            }
        }
    };

    private static async Task<Guid> CreateDrillAsync(HttpClient client, string title) =>
        await PostDrillAsync(client, Drill(title));

    private static async Task<Guid> PostDrillAsync(HttpClient client, object drill)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync("/coaching/drills", drill, TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);
    }

    private async Task PublishDrillAsync(string title, int minAge, int maxAge, int group, int code, int focus)
    {
        Guid id = await PostDrillAsync(host.Officer, Drill(title, minAge, maxAge, group, code, focus));
        await ChangeStatusAsync(host.Officer, id, Publish, HttpStatusCode.NoContent);
    }

    private static async Task ChangeStatusAsync(HttpClient client, Guid id, int action, HttpStatusCode expected, string? note = null)
    {
        JsonElement drill = await GetAsync(client, $"/coaching/drills/{id}");
        int version = drill.GetProperty("publication").GetProperty("version").GetInt32();

        using HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/coaching/drills/{id}/status", new { action, note, version }, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private static Task<JsonElement> GetAsync(HttpClient client, string path) =>
        client.GetFromJsonAsync<JsonElement>(path, TestContext.Current.CancellationToken);

    private static Task<JsonElement> ListAsync(HttpClient client, string path) => GetAsync(client, $"/coaching/{path}");

    private static async Task<string[]> TitlesAsync(HttpClient client, string kind, string search, string filters = "", string view = "Library")
    {
        JsonElement page = await ListAsync(
            client, string.Create(CultureInfo.InvariantCulture, $"{kind}?view={view}&search={Uri.EscapeDataString(search)}{filters}"));

        return [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()!)];
    }

    private static async Task<HttpStatusCode> StatusOfAsync(HttpClient client, string path)
    {
        using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
