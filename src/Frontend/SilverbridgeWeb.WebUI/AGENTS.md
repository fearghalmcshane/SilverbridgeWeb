# WebUI — agent guide

These rules add to the root [AGENTS.md](../../../AGENTS.md). Full design reference: [docs/frontend/design-system.md](../../../docs/frontend/design-system.md). Use the `add-webui-page` skill for new pages and the `frontend-designer` agent for UI work.

Blazor **Interactive Server** with **MudBlazor** and a custom theme (blue `#263C9F`, yellow `#FCCF02`). This is the only externally exposed resource: it serves the site, calls the private API, and relays external webhooks.

## Layout

| Folder | Contents |
|---|---|
| `Pages/` | Routable pages (`@page`). Admin pages under `Pages/Admin/` |
| `Components/Shared/` | `PageHeader`, `SectionHeader`, `StatePanel` and other shared building blocks |
| `Components/News`, `Components/Fixtures`, `Components/Bookings`, `Components/ScoreConnect` | Feature components |
| `Layout/` | Main layout and navigation (links in `SiteNavigation.cs`) |
| `Theme/`, `Services/Theme/` | MudBlazor palettes/tokens, light/dark preference (system default + persisted override) |
| `Services/ApiClients/` | Typed `HttpClient`s for the API (one per backend module) |
| `Services/Webhooks/` | Relays for Clerk, Team Tally, and Stripe webhooks → API |
| `Services/Authorization/` | `AppPermissions` / `AppRoles`. These must match the backend permission codes |
| `Services/ScoreConnect/` | Cached live-score status (`ILiveScoreStatusProvider`) |
| `Content/Documents/` | Markdown club documents (e.g. AGM booklet) |
| `wwwroot/css/app.css` | Global styles only. Page styles go in scoped `.razor.css` |

## Rules

- **Design:** account, admin and form pages use `PageHeader` / `SectionHeader` / `StatePanel` by default. Public pages can have their own layout and header. See [what is fixed and what is open](../../../docs/frontend/design-system.md#what-is-fixed-and-what-is-open).
- **Accessibility:** the [accessibility and layout rules](../../../docs/frontend/design-system.md#accessibility-and-layout-rules) apply to every page.
- **Page root and scoped CSS:** the root is a plain element, normally `<div class="page-container …">`, not `MudContainer`. Scoped rules for a class passed to a MudBlazor component need `::deep` (`ScopedCssTests` checks this).
- **Dates:** show club and match dates via `ClubTime` (explicit `Europe/Dublin`), never server-local time or raw UTC.
- **API access:** go through a typed client in `Services/ApiClients` registered in `Program.cs` with base address `https+http://silverbridgeweb-api/` (Aspire service discovery). Add `.AddHttpMessageHandler<AuthorizationHandler>()` when the endpoint needs the user's token.
- **Resilience:** the standard resilience handler is on by default. Call `.RemoveAllResilienceHandlers()` for webhook relays (the provider retries) and non-retry-safe uploads (`NewsApiClient`).
- **Auth:** Clerk OIDC with a cookie session. Gate UI with `AuthorizeView`/`[Authorize]` using `AppPermissions`/`AppRoles`. The API still enforces authorization, so UI gating is cosmetic.
- **Live score:** UI state comes from the cached `ILiveScoreStatusProvider`. The FSL JS widget (`wwwroot/js/fslScoreboard.js`) polls separately. See [docs/integrations/fsl-scoreconnect.md](../../../docs/integrations/fsl-scoreconnect.md).

## Verify

```bash
dotnet build
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests          # bUnit
dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.BrowserTests            # Playwright (install Chromium first)
```

For visual changes, also follow [Checking a UI change](../../../docs/frontend/design-system.md#checking-a-ui-change).
