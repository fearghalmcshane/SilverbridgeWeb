using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SilverbridgeWeb.Modules.Users.IntegrationTests;

public sealed class UserAdministrationPostgreSqlTests(UsersHost host) : IClassFixture<UsersHost>
{
    [Theory]
    [InlineData("niamh o'neill")]
    [InlineData("NIAMH@")]
    [InlineData(" neill ")]
    public async Task Search_FindsAUserByNameOrEmail(string search)
    {
        string unique = Guid.NewGuid().ToString("N");
        Guid id = await host.AddUserAsync("Niamh", "O'Neill", $"niamh@{unique}.test");
        await host.AddUserAsync("Pat", "Casey", $"pat@{unique}.test");

        JsonElement page = await GetUsersAsync($"?pageSize=100&search={Uri.EscapeDataString(search)}");

        JsonElement user = Assert.Single(page.GetProperty("items").EnumerateArray(), u => u.GetProperty("id").GetGuid() == id);
        Assert.Equal("Niamh", user.GetProperty("firstName").GetString());
        Assert.Equal(["Member"], Roles(user));
        Assert.DoesNotContain(page.GetProperty("items").EnumerateArray(), u => u.GetProperty("firstName").GetString() == "Pat");
    }

    [Fact]
    public async Task Search_TreatsWildcardsAsTextAndPagesTheResults()
    {
        string unique = Guid.NewGuid().ToString("N");
        await host.AddUserAsync("Ann", "Byrne", $"a_{unique}@example.test");
        await host.AddUserAsync("Bea", "Byrne", $"b_{unique}@example.test");

        JsonElement wildcard = await GetUsersAsync($"?search=%25{unique}");
        JsonElement second = await GetUsersAsync($"?search={unique}&page=2&pageSize=1");

        Assert.Equal(0, wildcard.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, second.GetProperty("totalCount").GetInt32());
        Assert.Equal("Bea", Assert.Single(second.GetProperty("items").EnumerateArray()).GetProperty("firstName").GetString());
    }

    [Fact]
    public async Task Roles_CanBeAddedTwiceAndRemoved()
    {
        string email = $"{Guid.NewGuid():N}@example.test";
        Guid id = await host.AddUserAsync("Tom", "Reel", email);

        Assert.Equal(HttpStatusCode.NoContent, await AssignAsync(id, "Treasurer"));
        Assert.Equal(HttpStatusCode.NoContent, await AssignAsync(id, "Treasurer"));
        Assert.Equal(["Member", "Treasurer"], await RolesOfAsync(email));

        using HttpResponseMessage removed = await host.Client.DeleteAsync($"/users/{id}/roles/Treasurer", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Member"], await RolesOfAsync(email));
    }

    [Fact]
    public async Task List_NeedsTheRolePermission()
    {
        using HttpClient member = host.CreateClientWith("users:read users:update");

        using HttpResponseMessage response = await member.GetAsync("/users", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CoachingOfficer_AddsAndRemovesCoachesButNoOtherRole()
    {
        using HttpClient officer = host.CreateClientWith("users:read users:coaches:manage");
        string email = $"{Guid.NewGuid():N}@example.test";
        Guid id = await host.AddUserAsync("Sean", "Murphy", email);

        Assert.False(Assert.Single(await GetCoachesAsync(officer, $"?search={email}")).GetProperty("isCoach").GetBoolean());
        Assert.DoesNotContain(await GetCoachesAsync(officer, string.Empty), c => c.GetProperty("id").GetGuid() == id);

        using HttpResponseMessage added = await officer.PutAsync($"/users/coaches/{id}", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Contains(await GetCoachesAsync(officer, string.Empty), c => c.GetProperty("id").GetGuid() == id);
        Assert.Equal(["Coach", "Member"], await RolesOfAsync(email));

        using HttpResponseMessage promoted = await officer.PostAsJsonAsync(
            $"/users/{id}/roles", new { roleName = "Administrator" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, promoted.StatusCode);

        using HttpResponseMessage removed = await officer.DeleteAsync($"/users/coaches/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Member"], await RolesOfAsync(email));
    }

    [Fact]
    public async Task CoachSearch_NeedsEnoughToFindAPerson()
    {
        using HttpClient officer = host.CreateClientWith("users:coaches:manage");
        using HttpClient member = host.CreateClientWith("users:read");

        using HttpResponseMessage tooShort = await officer.GetAsync("/users/coaches?search=a", TestContext.Current.CancellationToken);
        using HttpResponseMessage forbidden = await member.GetAsync("/users/coaches", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    private static async Task<List<JsonElement>> GetCoachesAsync(HttpClient client, string query) =>
        [.. (await client.GetFromJsonAsync<JsonElement>($"/users/coaches{query}", TestContext.Current.CancellationToken)).EnumerateArray()];

    private static string?[] Roles(JsonElement user) =>
        user.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToArray();

    private Task<JsonElement> GetUsersAsync(string query) =>
        host.Client.GetFromJsonAsync<JsonElement>($"/users{query}", TestContext.Current.CancellationToken);

    private async Task<string?[]> RolesOfAsync(string email) =>
        Roles(Assert.Single((await GetUsersAsync($"?search={email}")).GetProperty("items").EnumerateArray()));

    private async Task<HttpStatusCode> AssignAsync(Guid userId, string roleName)
    {
        using HttpResponseMessage response = await host.Client.PostAsJsonAsync(
            $"/users/{userId}/roles", new { roleName }, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }
}
