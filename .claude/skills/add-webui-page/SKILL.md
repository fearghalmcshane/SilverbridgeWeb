---
name: add-webui-page
description: Adds a page or component to the Blazor Interactive Server WebUI (src/Frontend/SilverbridgeWeb.WebUI) using MudBlazor and the shared PageHeader/SectionHeader/StatePanel components, a typed API client with Aspire service discovery, auth gating, Europe/Dublin dates via ClubTime, scoped CSS, navigation links and a bUnit test. Use when asked to "add a page", "new screen", "admin page", "show X on the website", "add a Blazor component", "call the API from the UI", "add a nav link", or to build UI for a new backend endpoint.
---

# Add a WebUI page

The WebUI is Blazor **Interactive Server** (`<Routes @rendermode="InteractiveServer" />` in `App.razor`) with MudBlazor.
It never touches the database; it calls `silverbridgeweb-api` through typed HTTP clients.

Reference files:

| Need | Example |
|---|---|
| Authenticated page with API client, loading/error/empty states, table, ClubTime | `src/Frontend/SilverbridgeWeb.WebUI/Pages/Account/MyPayments.razor` (+ `.razor.css`) |
| Permission-gated admin page | `src/Frontend/SilverbridgeWeb.WebUI/Pages/Admin/Payments.razor` |
| Simple static page | `src/Frontend/SilverbridgeWeb.WebUI/Pages/Committee.razor` |
| Typed API client | `src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/PaymentsApiClient.cs` |
| Client registration | `src/Frontend/SilverbridgeWeb.WebUI/Program.cs` |
| Shared components | `src/Frontend/SilverbridgeWeb.WebUI/Components/Shared/` |
| Navigation | `src/Frontend/SilverbridgeWeb.WebUI/Layout/SiteNavigation.cs` (public and admin links), account menu in `Components/LoginDisplay.razor` |
| bUnit tests | `src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests/StatePanelTests.cs`, `LiveScoreTests.cs` |

## Steps

1. **Design it.** Read "What is fixed and what is open" and the accessibility rules in `docs/frontend/design-system.md`. Decide who
   the page is for, the one thing they should notice or do first, and a layout that suits the content. Existing pages are examples,
   not a template: public pages can have their own header and composition, while account, admin and form pages use
   `PageHeader` / `SectionHeader` / `StatePanel` by default (parameters are in the design system doc).

2. **Create the page** in `Pages/` (sub-folder per area: `Pages/Admin/`, `Pages/Account/`, `Pages/News/` ...) with a scoped
   stylesheet next to it (`MyThing.razor` + `MyThing.razor.css`). `_Imports.razor` already imports MudBlazor,
   `Components.Shared`, `Layout` and `Services`; add `@using SilverbridgeWeb.WebUI.Services.ApiClients` (and
   `...Services.Authorization` if needed) per page. The technical frame, with the design left to you:

   ```razor
   @page "/account/things"
   @attribute [Authorize]
   @inject ThingsApiClient ThingsApiClient

   @using SilverbridgeWeb.WebUI.Services.ApiClients

   <PageTitle>My things - Silverbridge Harps GAC</PageTitle>

   <div class="page-container things-page">
       @* One h1: PageHeader or your own header. *@
       @* Handle all four states: loading, error (Role="alert"), empty and loaded. *@
   </div>
   ```

   Load data in `OnInitializedAsync`, catch `HttpRequestException` and show a friendly error; `MyPayments.razor` shows the full pattern.

   - `Routes.razor` moves focus to the `h1` on navigation (`FocusOnNavigate Selector="h1"`), so a custom header needs one too.
   - `<PageTitle>` format: `<Page> - Silverbridge Harps GAC`.
   - For narrow screens: let flex rows `flex-wrap: wrap`, use `min-width: 0` / `overflow-wrap: anywhere` on text, and
     `Breakpoint="Breakpoint.Sm"` on `MudTable`.
   - Use palette colours (`Color.Primary`, `var(--mud-palette-*)`) or the `--silverbridge-*` CSS variables, not hex values.
   - Page-specific CSS goes in the scoped `.razor.css`; use `::deep` to style MudBlazor component internals
     (`.my-payments-section ::deep .subscription-card`). Globals only in `wwwroot/css/app.css`.

3. **Dates and times**: the server runs in UTC, so never use `ToLocalTime()`/`LocalDateTime`. Display with
   `ClubTime.ToLocal(utc)`; convert user-entered club-local times back with `ClubTime.ToUtc(local)` / `ClubTime.ToUtcIso(local)`;
   "today" is `ClubTime.Today` (`Services/ClubTime.cs`, explicit `Europe/Dublin`). Format with the `en-GB` culture.

4. **Typed API client** (if the page needs new API calls). Add methods to the module's existing client in
   `Services/ApiClients/` or create `<Module>ApiClient.cs`:

   ```csharp
   using System.Net.Http.Json;

   namespace SilverbridgeWeb.WebUI.Services.ApiClients;

   internal sealed class ThingsApiClient(HttpClient httpClient) : IApiClient
   {
       public string BaseEndpoint => "/things";

       public async Task<IReadOnlyList<ThingResponse>?> GetMyThingsAsync(CancellationToken cancellationToken = default)
       {
           return await httpClient.GetFromJsonAsync<IReadOnlyList<ThingResponse>>($"{BaseEndpoint}/me", cancellationToken);
       }
   }

   internal sealed record ThingResponse(Guid Id, string Name, DateTime CreatedAtUtc);
   ```

   Response records are `internal` and mirror the API JSON. For commands, check the status and surface ProblemDetails like
   `PaymentsApiClient.EnsureSuccessAsync` (throws `HttpRequestException` with the problem `detail`). Register a new client in
   `Program.cs`, attaching the user's token with `AuthorizationHandler` for protected endpoints:

   ```csharp
   builder.Services.AddHttpClient<ThingsApiClient>(client =>
   {
       client.BaseAddress = new("https+http://silverbridgeweb-api/");
   })
   .AddHttpMessageHandler<AuthorizationHandler>();
   ```

   Omit `AddHttpMessageHandler<AuthorizationHandler>()` only for fully anonymous APIs (as `FoireannApiClient`).

5. **Authorization**
   - Signed-in only: `@attribute [Authorize]`. It is enforced when the page URL is requested (cookie challenge →
     `/authentication/login`), but `Routes.razor` uses `RouteView`, not `AuthorizeRouteView`, so in-app navigation inside the
     interactive circuit does not re-check it — the page must still cope with failed API calls, and the API is the real gate.
     Inside markup, use `<AuthorizeView>` for signed-in/anonymous variants (`Pages/Categories.razor`).
   - Permission-gated: there are no permission policies in the WebUI. Do what `Pages/Admin/Payments.razor` does — call
     `UsersApiClient.GetPermissionsAsync()` in `OnInitializedAsync`, check `AppPermissions.<X>`
     (`Services/Authorization/AppPermissions.cs`), and render an "Access unavailable" `StatePanel` otherwise. Role checks use
     `UsersApiClient.GetRolesAsync()` + `AppRoles`. The API enforces the real permission; the UI check only hides things.

6. **Navigation**: add links in `Layout/SiteNavigation.cs`, which feeds both the desktop bar and the mobile drawer. Public/club pages go in
   `GetGroups` (gate with a flag like `canViewBookings`), admin pages in `GetAdminItems` (gated by `AppRoles`). Personal pages go in the
   account menu in `Components/LoginDisplay.razor` (`<MudMenuItem Href="/account/x">`).

7. **bUnit test** in `src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests` (xUnit v3 + FluentAssertions; WebUI internals are
   visible to it via `Properties/AssemblyInfo.cs`). Register MudBlazor and fake the API with an `HttpMessageHandler`
   (as the `*WebhookRelayTests` do) behind a real typed client:

   ```csharp
   public sealed class MyThingsTests : IDisposable
   {
       private readonly BunitContext _context = new();

       public MyThingsTests()
       {
           _context.Services.AddMudServices();
           _context.JSInterop.Mode = JSRuntimeMode.Loose;
           _context.AddAuthorization().SetAuthorized("Test member");
       }

       [Fact]
       public void ShowsEmptyState_WhenUserHasNoThings()
       {
           using HttpClient http = new(new StubHandler("[]")) { BaseAddress = new("https://silverbridgeweb-api/") };
           _context.Services.AddSingleton(new ThingsApiClient(http));

           IRenderedComponent<MyThings> cut = _context.Render<MyThings>();

           cut.WaitForAssertion(() => cut.Find("h2").TextContent.Should().Contain("No things yet"));
           cut.FindAll("h1").Should().ContainSingle();
       }

       public void Dispose() => _context.Dispose();
   }
   ```

   (`StubHandler` is a small `HttpMessageHandler` returning the given JSON.) Pure helpers (formatting, status mapping) get plain
   unit tests in the same project (`MoneyTests.cs`).

8. **Browser test (optional)**: `src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests` runs Playwright against a **static harness**
   (`Harness/index.html` served by `HarnessFixture`), not the real Blazor app — use it only for JS/CSS behaviour (theme scripts,
   layout at 320px), linking extra assets in the csproj like `themeBootstrap.js`.

## Verify

```bash
dotnet build
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests --filter-class "*MyThingsTests"
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests
# only if you changed browser tests / harness (Chromium installed once per build output):
pwsh src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests/bin/Debug/net11.0/playwright.ps1 install chromium
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests
```

Then run `aspire start`, open the `silverbridgeweb-webui` URL from `aspire describe`, and follow "Checking a UI change" in
`docs/frontend/design-system.md`, including the review rounds for a new page or redesign.

## Common mistakes

- No `h1`, or a second one (e.g. a `MudText Typo="Typo.h1"`) — breaks heading structure and focus-on-navigate.
- `DateTime.ToLocalTime()` / `DateTimeOffset.LocalDateTime` — shows UTC in production. Use `ClubTime`.
- Hard-coding the API URL or using `localhost` — always `https+http://silverbridgeweb-api/` via service discovery.
- Forgetting `.AddHttpMessageHandler<AuthorizationHandler>()` → 401s from the API for signed-in users.
- Assuming a hidden nav link is security — the API endpoint must `RequireAuthorization(<permission>)`.
- Calling the API from `OnAfterRenderAsync` without need, or not handling `HttpRequestException` (the circuit shows the error UI).
- Expecting the Playwright tests to exercise your Razor page — they only load the static harness.
