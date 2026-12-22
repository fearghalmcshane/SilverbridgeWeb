# WebUI design system

The WebUI ([src/Frontend/SilverbridgeWeb.WebUI](../../src/Frontend/SilverbridgeWeb.WebUI)) is Blazor **Interactive Server** with **MudBlazor**. These are the rules for new and changed pages. Folder layout and WebUI coding rules are in [src/Frontend/SilverbridgeWeb.WebUI/AGENTS.md](../../src/Frontend/SilverbridgeWeb.WebUI/AGENTS.md).

## What is fixed and what is open

**Fixed on every page:** the brand colours and theme tokens, the [accessibility and layout rules](#accessibility-and-layout-rules), light and dark mode, and dates through `ClubTime`. A new typeface or palette change affects the whole site, so propose it first.

**Open:** layout, composition, hierarchy, imagery, motion and new components. Existing pages are examples, not a template to copy.

- **Public pages** (home, news, club, fixtures and similar) should have a character of their own that suits their content. A custom header or full-width section is welcome; [Home.razor](../../src/Frontend/SilverbridgeWeb.WebUI/Pages/Home.razor) has its own hero.
- **Account, admin and form pages** are for getting a task done. Default to the shared components below, because consistency helps people there.

## Theme

Source: [Theme/SilverbridgeTheme.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Theme/SilverbridgeTheme.cs), applied by `MudThemeProvider` in [Layout/MainLayout.razor](../../src/Frontend/SilverbridgeWeb.WebUI/Layout/MainLayout.razor).

| Token | Light | Dark |
|---|---|---|
| Brand blue `#263C9F` (`BrandBlue`) | `Primary`, app bar background, drawer icons | `Primary` is the lighter `#AAB9FF` |
| Brand yellow `#FCCF02` (`BrandYellow`) | Not in the light palette. `Secondary` is the accessible gold `#735A00` (`AccessibleGold`). Yellow appears through `--silverbridge-yellow` (focus outline, skip link, accents). | `Secondary` |
| Tertiary | `#0C6B58` | `#69D6BC` |
| Background / Surface | `#F5F7FC` / `#FFFFFF` | `#0C1224` / `#151F38` |

Layout properties: border radius `12px`, app bar height `68px`, left drawer width `284px`.

Typeface: **Inter** (SIL OFL 1.1), self-hosted from `wwwroot/fonts` and set in both `app.css` and `MudTheme.Typography`.

- Use MudBlazor `Color.Primary` / `Color.Secondary` etc. rather than hard-coded hex values, so both palettes work.
- Global CSS custom properties in [wwwroot/css/app.css](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/css/app.css): `--silverbridge-blue`, `--silverbridge-yellow`, `--silverbridge-ink`, `--silverbridge-content-width` (1440px), `--silverbridge-reading-width` (760px), `--silverbridge-section-space`.
- Global utility classes in `app.css` include `.page-container--form`, `.page-container--focused`, `.page-container`, `.page-section`, `.reading-width`, `.surface-card`, `.brand-accent`, `.media-cover` and `.visually-hidden`.

## Page width and navigation

Start every page with a plain element, not `MudContainer`, so scoped CSS works. Use `page-container` so pages share the same content edge. A public page can have full-width sections outside it, as the home page does:

| Root element | Use for |
|---|---|
| `<div class="page-container my-page">` | Standard page (1440px shell) |
| `<div class="page-container page-container--form my-page">` | Forms and lists: same left edge, content stops at 60rem |
| `<div class="page-container page-container--focused my-page">` | Single-task pages such as checkout: centred, 44rem |

Links live in [Layout/SiteNavigation.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Layout/SiteNavigation.cs). From 1280px `DesktopNav` shows them in the app bar; below that `NavMenu` shows them in the drawer. The breakpoint is in both `DesktopNav.razor.css` and `MainLayout.razor.css`. `SiteNavigation` also builds the **Admin** group from the user's roles; add new admin pages there, not to the account menu.

The app bar shows the harp alone (`images/harp.webp`, transparent), because the crest's lettering can't be read that small. Use the full crest (`images/bridge.jpg`) only from about 96px up.

## Light and dark mode

- The default preference is **System**, which follows `prefers-color-scheme`. Users can pick System, Light or Dark from the app bar menu.
- The choice is stored in `localStorage` under `silverbridge-theme-preference` ([wwwroot/js/themePreference.js](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/js/themePreference.js)). [themeBootstrap.js](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/js/themeBootstrap.js) runs in `<head>` before render and sets `data-theme-preference` and `color-scheme` on `<html>`, which avoids a flash of the wrong theme.
- `ThemePreferenceService` ([Services/Theme](../../src/Frontend/SilverbridgeWeb.WebUI/Services/Theme)) bridges the JS module and Blazor, and raises `SystemThemeChanged` when the OS theme changes. If browser storage or JS interop is unavailable, the selected theme stays in effect for the current page session but isn't restored after a reload.
- Check every visual change in **both** modes.

## Shared page components

Source: [Components/Shared](../../src/Frontend/SilverbridgeWeb.WebUI/Components/Shared). Use them by default on account, admin and form pages, and wherever they suit a public page. Use `StatePanel` for loading, empty and error states everywhere unless the page has a better way to show them.

### `PageHeader`

Renders the page's single `<h1>`, wrapped in `<header aria-labelledby>`.

| Parameter | Type | Notes |
|---|---|---|
| `Title` | `string` | **Required** (`EditorRequired`). Rendered as `h1`. |
| `Eyebrow` | `string?` | Small label above the title. |
| `Description` | `string?` | Intro paragraph. |
| `Actions` | `RenderFragment?` | Buttons in a wrapping `MudStack`. |

```razor
<PageHeader Eyebrow="Follow the teams" Title="Fixtures &amp; results" Description="..." />
```

### `SectionHeader`

A section heading (`<h2>`) with the same shape.

| Parameter | Type | Notes |
|---|---|---|
| `Title` | `string` | **Required**. Rendered as `h2`. |
| `Description` | `string?` | |
| `Actions` | `RenderFragment?` | |

### `StatePanel`

Loading, empty, error and success states. It renders an outlined `MudPaper` with an icon, an `h2` title, an optional description and actions, and is announced to assistive technology.

| Parameter | Type | Default |
|---|---|---|
| `Title` | `string` | **Required** |
| `Description` | `string?` | |
| `Icon` | `string` | `Icons.Material.Outlined.Info` |
| `IconColor` | `Color` | `Color.Primary` |
| `Actions` | `RenderFragment?` | |
| `Role` | `string` | `"status"` (use `"alert"` for errors) |
| `AriaLive` | `string` | `"polite"` |

### `NewsCard` and `FixtureCard`

`Components/News/NewsCard` is the only news card (home and news list). It shows the whole picture over a blurred copy of itself, never cropped, and its title link covers the card. `Components/Fixtures/FixtureCard` is the only fixture or result card.

Component tests: `SharedHeaderTests`, `StatePanelTests` in [ComponentTests](../../src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests).

## Accessibility and layout rules

- **Exactly one `h1` per page**, from `PageHeader` or a custom header. Focus moves to it on navigation. Section titles are `h2` (`SectionHeader`, `StatePanel`).
- **Visible keyboard focus.** `app.css` gives `:focus-visible` a 3px yellow outline. Don't remove outlines on interactive elements. The layout has a "Skip to main content" link targeting `#main-content` (`MudMainContent`, `tabindex="-1"`).
- **Works at 320px wide without horizontal scrolling.** `html` has `min-width: 320px`. `body` uses `overflow-x: hidden` as a safety net, so check that content still fits at 320px rather than relying on clipping. Media (`img`, `video`, `iframe`) is `max-width: 100%`.
- Respect `prefers-reduced-motion` (`app.css` has a reduced-motion block).
- Give icon-only buttons an accessible label (`AriaLabel`). Decorative icons use `aria-hidden="true"`.

## Where styles go

- **Page- or component-specific styles:** a scoped `<Component>.razor.css` next to the component, bundled into `SilverbridgeWeb.WebUI.styles.css`.
- **Classes passed to MudBlazor components need `::deep`.** Blazor scopes only the plain elements in a component's own markup, so `.card { }` never matches `<MudCard Class="card">`. Write `::deep .card { }`, inside a plain root element. `ScopedCssTests` fails on rules that can't match.
- **Global foundations only** (tokens, resets, focus, utilities): [wwwroot/css/app.css](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/css/app.css).
- Load order in [App.razor](../../src/Frontend/SilverbridgeWeb.WebUI/App.razor): MudBlazor CSS → `css/app.css` → scoped styles bundle.

## Dates and times: `ClubTime`

The server renders in UTC (deployed containers run in UTC), so `ToLocalTime()` / `LocalDateTime` would show UTC to users. Always convert through [Services/ClubTime.cs](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ClubTime.cs), which uses the explicit `Europe/Dublin` zone:

| Member | Use |
|---|---|
| `ClubTime.ToLocal(DateTime utc)` / `ToLocal(DateTimeOffset)` | Display a UTC value in club time |
| `ClubTime.ToUtc(DateTime clubLocal)` | Convert form input (club time) to UTC |
| `ClubTime.ToUtcIso(DateTime clubLocal)` | ISO-8601 UTC string (`yyyy-MM-ddTHH:mm:ssZ`) for API query strings |
| `ClubTime.Today` | Today's date in club time |

## Checking a UI change

1. `dotnet test --project src/Frontend/test/SilverbridgeWeb.WebUI.ComponentTests` (bUnit).
2. If theme or bootstrap scripts changed, run the Playwright browser tests (see [testing.md](../testing.md)).
3. View the page at 320px and desktop width, in light and dark mode, using only the keyboard.
4. For a new page or a redesign, treat the first working version as a draft. Look at the rendered page, get a critique from someone (or a subagent) who hasn't worked on it, and improve the weakest parts. Two rounds at most. Skip this for small fixes.
5. Say what you couldn't check, such as signed-in pages without a test account.
