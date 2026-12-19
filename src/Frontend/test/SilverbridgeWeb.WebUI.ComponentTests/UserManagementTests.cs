using System.Net;
using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using SilverbridgeWeb.WebUI.Pages.Admin;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class UserManagementTests : IAsyncDisposable
{
    private static readonly Guid Admin = Guid.Parse("0198a000-0000-7000-8000-000000000001");
    private static readonly Guid Niamh = Guid.Parse("0198a000-0000-7000-8000-000000000002");

    private static readonly string[] AdminRoles = ["Administrator", "Member"];

    private readonly BunitContext _context = new();
    private readonly FakeApi _api = new();
    private readonly HttpClient _client;

    public UserManagementTests()
    {
        _client = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(new UsersApiClient(_client));
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Render<MudPopoverProvider>();
    }

    [Fact]
    public void SearchAsksTheApiForMatchingUsers()
    {
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();
        cut.FindAll(".user-row").Should().HaveCount(2);

        cut.Find(".user-search input").Input("o'neill & co");

        cut.WaitForAssertion(() => cut.FindAll(".user-row").Should().ContainSingle().Which.TextContent.Should().Contain("Niamh O'Neill"));
        _api.LastSearch.Should().Be("o'neill & co");
    }

    [Fact]
    public void SavingSendsOnlyTheRolesThatChanged()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();
        cut.Find("[aria-label=\"Change roles for Niamh O'Neill\"]").Click();

        Role(dialogs, "Treasurer").Change(false);
        Role(dialogs, "Booking Administrator").Change(true);
        Save(dialogs).Click();

        cut.WaitForAssertion(() => _api.Changes.Should().Equal(
            $"POST /users/{Niamh}/roles", $"DELETE /users/{Niamh}/roles/Treasurer"));
    }

    [Fact]
    public void FailedSaveKeepsTheDialogOpenAndShowsTheRealRoles()
    {
        _api.FailChanges = true;
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();
        cut.Find("[aria-label=\"Change roles for Niamh O'Neill\"]").Click();

        Role(dialogs, "Administrator").Change(true);
        Save(dialogs).Click();

        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Not every change was saved"));
        Role(dialogs, "Administrator").HasAttribute("checked").Should().BeFalse();
        Role(dialogs, "Treasurer").HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void FailedSaveShowsRolesChangedBySomeoneElse()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();
        cut.Find("[aria-label=\"Change roles for Niamh O'Neill\"]").Click();

        _api.NiamhRoles = ["Booking Administrator", "Member"];
        _api.FailChanges = true;
        Role(dialogs, "Treasurer").Change(false);
        Save(dialogs).Click();

        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("The ticks show the roles they have now"));
        Role(dialogs, "Treasurer").HasAttribute("checked").Should().BeFalse();
        Role(dialogs, "Booking Administrator").HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void FailedSaveSaysWhenTheRolesCannotBeConfirmed()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();
        cut.Find("[aria-label=\"Change roles for Niamh O'Neill\"]").Click();

        _api.FailChanges = true;
        _api.FailUsers = true;
        Role(dialogs, "Treasurer").Change(false);
        Save(dialogs).Click();

        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("confirm their current roles"));
        dialogs.Markup.Should().NotContain("The ticks show");
    }

    [Fact]
    public void AdministratorsCannotRemoveTheirOwnAdministratorRole()
    {
        IRenderedComponent<MudDialogProvider> dialogs = _context.Render<MudDialogProvider>();
        IRenderedComponent<UserManagement> cut = _context.Render<UserManagement>();

        cut.Find("[aria-label=\"Change roles for Pat Casey\"]").Click();

        Role(dialogs, "Administrator").HasAttribute("disabled").Should().BeTrue();
        Role(dialogs, "Treasurer").HasAttribute("disabled").Should().BeFalse();
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        _client.Dispose();
        _api.Dispose();
    }

    private static IElement Role(IRenderedComponent<MudDialogProvider> dialogs, string name) =>
        dialogs.FindAll(".role-option").Single(o => o.QuerySelector("strong")!.TextContent == name).QuerySelector("input")!;

    private static IElement Save(IRenderedComponent<MudDialogProvider> dialogs) =>
        dialogs.FindAll("button").Single(b => b.TextContent.Contains("Save changes", StringComparison.Ordinal));

    private sealed class FakeApi : HttpMessageHandler
    {
        public bool FailChanges { get; set; }

        public bool FailUsers { get; set; }

        public string[] NiamhRoles { get; set; } = ["Member", "Treasurer"];

        public string? LastSearch { get; private set; }

        public List<string> Changes { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);

            if (request.Method != HttpMethod.Get)
            {
                Changes.Add($"{request.Method} {path}");
                return Task.FromResult(new HttpResponseMessage(FailChanges ? HttpStatusCode.InternalServerError : HttpStatusCode.NoContent));
            }

            if (path == "/users/roles")
            {
                return Json(new { userId = Admin, roles = AdminRoles });
            }

            if (FailUsers)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }

            LastSearch = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["search"];
            object[] users =
            [
                new { id = Niamh, email = "niamh@example.test", firstName = "Niamh", lastName = "O'Neill", roles = NiamhRoles },
                new { id = Admin, email = "pat@example.test", firstName = "Pat", lastName = "Casey", roles = AdminRoles }
            ];
            object[] items = LastSearch is null ? users : users[..1];

            return Json(new { items, totalCount = items.Length, page = 1, pageSize = 25 });
        }

        private static Task<HttpResponseMessage> Json(object value) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json")
            });
    }
}
