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

1. **Create the page** in `Pages/` (sub-folder per area: `Pages/Admin/`, `Pages/Account/`, `Pages/News/` ...) with a scoped
   stylesheet next to it (`MyThing.razor` + `MyThing.razor.css`). `_Imports.razor` already imports MudBlazor,
   `Components.Shared`, `Layout` and `Services`; add `@using SilverbridgeWeb.WebUI.Services.ApiClients` (and
   `...Services.Authorization` if needed) per page.

   ```razor
   @page "/account/things"
   @attribute [Authorize]
   @inject ThingsApiClient ThingsApiClient

   @using SilverbridgeWeb.WebUI.Services.ApiClients

   <PageTitle>My things - Silverbridge Harps GAC</PageTitle>

   <div class="page-container page-container--form things-page">
       <PageHeader Eyebrow="Your account"
                   Title="My things"
                   Description="Everything you have registered with the club." />

       @if (_loading)
       {
           <MudProgressLinear Indeterminate="true" Color="Color.Primary" aria-label="Loading things" />
       }
       else if (_error is not null)
       {
           <StatePanel Title="Things unavailable" Description="@_error"
                       Icon="@Icons.Material.Outlined.ErrorOutline" IconColor="Color.Error" Role="alert" />
       }
       else if (_things is { Count: 0 })
       {
           <StatePanel Title="No things yet" Description="Things you add will appear here."
                       Icon="@Icons.Material.Outlined.Inbox" />
       }
       else if (_things is not null)
       {
           <section class="things-section">
               <SectionHeader Title="Recent" />
               @foreach (ThingResponse thing in _things)
               {
                   <MudText>@thing.Name · @ClubTime.ToLocal(thing.CreatedAtUtc).ToString("d MMM yyyy HH:mm", System.Globalization.CultureInfo.GetCultureInfo("en-GB"))</MudText>
               }
           </section>
       }
   </div>

   @code {
       private IReadOnlyList<ThingResponse>? _things;
       private bool _loading = true;
       private string? _error;

       protected override async Task OnInitializedAsync()
       {
           try
           {
               _things = await ThingsApiClient.GetMyThingsAsync();
           }
           catch (HttpRequestException)
           {
               _error = "We could not load your things. Please try again shortly.";
           }
           finally
           {
               _loading = false;
           }
       }
   }
   ```

   Rules (see `docs/frontend/design-system.md`):
   - Exactly **one `h1`** — `PageHeader` renders it. `Routes.razor` moves focus to the `h1` on navigation (`FocusOnNavigate Selector="h1"`).
   - Use `SectionHeader` (renders `h2`) for sections; `StatePanel` (renders `h2`) for loading/empty/error/forbidden states.
   - `<PageTitle>` format: `<Page> - Silverbridge Harps GAC`.
   - Must work at **320px** wide with no horizontal scroll: let flex rows `flex-wrap: wrap`, use `min-width: 0` /
     `overflow-wrap: anywhere` on text, `Breakpoint="Breakpoint.Sm"` on `MudTable`.
   - Keep the global `:focus-visible` outline (yellow, `wwwroot/css/app.css`); never set `outline: none` on interactive elements.
   - Use MudBlazor palette colours (`Color.Primary`, `var(--mud-palette-*)`) or the `--silverbridge-*` CSS variables, not hex values;
     the theme (`Theme/SilverbridgeTheme.cs`) supports light and dark mode.
   - Page-specific CSS goes in the scoped `.razor.css`; use `::deep` to style MudBlazor component internals
     (`.my-payments-section ::deep .subscription-card`). Globals only in `wwwroot/css/app.css`.
   - Icon-only buttons need an `aria-label`; decorative icons `aria-hidden="true"`.

2. **Shared component parameters**

   | Component | Parameters |
   |---|---|
   | `PageHeader` | `Title` (required, `h1`), `Eyebrow`, `Description`, `Actions` (RenderFragment, e.g. buttons) |
   | `SectionHeader` | `Title` (required, `h2`), `Description`, `Actions` |
   | `StatePanel` | `Title` (required, `h2`), `Description`, `Icon` (default `Icons.Material.Outlined.Info`), `IconColor` (default `Color.Primary`), `Actions`, `Role` (default `"status"`; use `"alert"` for errors), `AriaLive` (default `"polite"`) |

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

Manually: `aspire start`, open the `silverbridgeweb-webui` URL from `aspire describe`, check the page at 320px width, in dark
mode, and by keyboard only.

## Common mistakes

- A second `h1` (e.g. a `MudText Typo="Typo.h1"`) or no `PageHeader` — breaks heading structure and focus-on-navigate.
- `DateTime.ToLocalTime()` / `DateTimeOffset.LocalDateTime` — shows UTC in production. Use `ClubTime`.
- Hard-coding the API URL or using `localhost` — always `https+http://silverbridgeweb-api/` via service discovery.
- Forgetting `.AddHttpMessageHandler<AuthorizationHandler>()` → 401s from the API for signed-in users.
- Assuming a hidden nav link is security — the API endpoint must `RequireAuthorization(<permission>)`.
- Fixed widths / non-wrapping flex rows that scroll horizontally at 320px.
- Calling the API from `OnAfterRenderAsync` without need, or not handling `HttpRequestException` (the circuit shows the error UI).
- Expecting the Playwright tests to exercise your Razor page — they only load the static harness.
