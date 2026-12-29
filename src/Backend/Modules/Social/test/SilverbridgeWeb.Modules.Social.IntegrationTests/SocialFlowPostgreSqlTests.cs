using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SilverbridgeWeb.Modules.Social.IntegrationTests;

public sealed class SocialFlowPostgreSqlTests(SocialHost host) : IClassFixture<SocialHost>
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    [Fact]
    public async Task Request_IsDraftedEditedAndApproved()
    {
        host.Generator.DuringCall = () => Task.CompletedTask;
        Guid id = await CreateAsync(["Facebook", "Instagram"], Jpeg);
        await DraftAllAsync();

        JsonElement[] posts = await GetPostsAsync(id);
        Assert.Equal(
            ["Facebook Event Happy: Bingo on Friday https://example.com/bingo in Irish", "Instagram Event Happy: Bingo on Friday https://example.com/bingo in Irish"],
            posts.Select(p => p.GetProperty("content").GetString()));

        string url = $"/social/posts/{posts[0].GetProperty("id").GetGuid()}";
        int version = posts[0].GetProperty("version").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, await PutAsync(host.Client, url, new { content = "Bingo, Friday 8pm", version }));
        Assert.Equal(HttpStatusCode.Conflict, await PutAsync(host.Client, $"{url}/approve", new { version }));
        Assert.Equal(HttpStatusCode.NoContent, await PutAsync(host.Client, $"{url}/approve", new { version = version + 1 }));

        JsonElement approved = (await GetPostsAsync(id))[0];
        Assert.Equal("Bingo, Friday 8pm", approved.GetProperty("content").GetString());
        Assert.Equal("Pat", approved.GetProperty("approvedByName").GetString());

        byte[] image = await host.Client.GetByteArrayAsync($"/social/requests/{id}/image", TestContext.Current.CancellationToken);
        Assert.Equal(Jpeg, image);

        JsonElement list = await host.Client.GetFromJsonAsync<JsonElement>("/social/requests", TestContext.Current.CancellationToken);
        JsonElement listed = Assert.Single(list.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        Assert.True(listed.GetProperty("hasImage").GetBoolean());
        Assert.Equal(2, listed.GetProperty("posts").GetArrayLength());
    }

    [Fact]
    public async Task EditDuringDrafting_WinsOverTheAiReply()
    {
        Guid id = await CreateAsync(["WhatsApp"]);
        Guid postId = (await GetPostsAsync(id))[0].GetProperty("id").GetGuid();
        HttpStatusCode? editStatus = null;
        host.Generator.DuringCall = async () =>
            editStatus ??= await PutAsync(host.Client, $"/social/posts/{postId}", new { content = "Written by hand", version = 0 });

        await DraftAllAsync();

        Assert.Equal(HttpStatusCode.NoContent, editStatus);
        Assert.Equal("Written by hand", (await GetPostsAsync(id))[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Upload_ThatIsNotAJpeg_IsRefused()
    {
        using HttpResponseMessage response = await PostAsync(host.Client, ["Facebook"], "<html>"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Link_ThatIsNotAWebAddress_IsRefused()
    {
        using HttpResponseMessage response = await PostAsync(host.Client, ["Facebook"], link: "javascript:alert(1)");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EachAction_NeedsItsOwnPermission()
    {
        using HttpClient reader = host.CreateClientWith("social:read");
        using HttpClient writer = host.CreateClientWith("social:read social:write");
        using HttpClient member = host.CreateClientWith(string.Empty);

        using HttpResponseMessage create = await PostAsync(reader, ["Facebook"]);
        using HttpResponseMessage list = await member.GetAsync("/social/requests", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await PutAsync(writer, $"/social/posts/{Guid.Empty}/approve", new { version = 1 }));
    }

    private async Task DraftAllAsync()
    {
        while (await host.DraftNextAsync())
        {
            // Keep going until nothing is due.
        }
    }

    private async Task<Guid> CreateAsync(string[] channels, byte[]? image = null)
    {
        using HttpResponseMessage response = await PostAsync(host.Client, channels, image);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);
    }

    private async Task<JsonElement[]> GetPostsAsync(Guid id)
    {
        JsonElement request = await host.Client.GetFromJsonAsync<JsonElement>(
            $"/social/requests/{id}",
            TestContext.Current.CancellationToken);
        return [.. request.GetProperty("posts").EnumerateArray()];
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string[] channels,
        byte[]? image = null,
        string link = "https://example.com/bingo")
    {
#pragma warning disable CA2000 // The form disposes the parts added to it.
        using MultipartFormDataContent form = [];
        form.Add(new StringContent("Event"), "type");
        form.Add(new StringContent("Bingo on Friday"), "brief");
        form.Add(new StringContent("Happy"), "tone");
        form.Add(new StringContent(link), "link");
        form.Add(new StringContent("true"), "includeIrish");
        foreach (string channel in channels)
        {
            form.Add(new StringContent(channel), "channels");
        }

        if (image is not null)
        {
            form.Add(new ByteArrayContent(image), "image", "photo.jpg");
            form.Add(new StringContent("A bingo card"), "imageAltText");
        }
#pragma warning restore CA2000

        return await client.PostAsync("/social/requests", form, TestContext.Current.CancellationToken);
    }

    private static async Task<HttpStatusCode> PutAsync(HttpClient client, string url, object body)
    {
        using HttpResponseMessage response = await client.PutAsJsonAsync(url, body, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
