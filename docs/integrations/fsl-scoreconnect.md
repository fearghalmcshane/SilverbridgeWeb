# Live score (FSL ScoreConnect)

The club's pitchside scoreboard is connected to FSL ScoreConnect. The site shows the live score in two independent ways.

Code:

- Page: [Pages/LiveScore.razor](../../src/Frontend/SilverbridgeWeb.WebUI/Pages/LiveScore.razor) (`/live-score`)
- FSL widget: [wwwroot/js/fslScoreboard.js](../../src/Frontend/SilverbridgeWeb.WebUI/wwwroot/js/fslScoreboard.js)
- Server status: [Services/ScoreConnect](../../src/Frontend/SilverbridgeWeb.WebUI/Services/ScoreConnect) (`ILiveScoreStatusProvider`, `LiveScoreStatusService`, `LiveScoreRefresher`, `ScoreConnectOptions`)
- Components: [Components/ScoreConnect](../../src/Frontend/SilverbridgeWeb.WebUI/Components/ScoreConnect) (`ClubScoreboard`, `LiveNowBanner`, `LiveScoreboard`, `LiveScoreNavLink`)

This is WebUI-only. No backend module or API endpoint is involved.

## Behaviour

`/live-score` embeds the FSL ScoreConnect widget (`wwwroot/js/fslScoreboard.js`), which polls the club's pitchside board from the browser. Separately, the WebUI server reads the same board status through `LiveScoreStatusService` (`Services/ScoreConnect/`) to drive the "Live score" nav badge, the home page "Live now" banner, the page's "No game on right now" empty state, and `ClubScoreboard` — our own Blazor scoreboard design, currently shown as a preview below the FSL widget. The status is cached in memory (3s by default) and shared by all visitors; `ClubScoreboard` refreshes every 3s (ticking the clock locally each second) and the badge, banner and page every 30s.

Concurrent server-side cache misses are coordinated per board across provider instances. Provider failures, including resilience timeouts and open circuits, are logged and cached as unavailable; caller cancellation still propagates.

## Configuration

Defaults target the Silverbridge board and can be overridden with a `ScoreConnect` configuration section in the WebUI:

| Key | Default |
|---|---|
| `ApiBaseUrl` | FSL's Supabase base URL (see `ScoreConnectOptions`) |
| `PublishableKey` | FSL's publishable browser key |
| `BoardId` | `SILVERBRIDGESB` |
| `CacheDuration` | 3 seconds |
| `RefreshInterval` | 30 seconds (badge, banner, page) |
| `ScoreboardRefreshInterval` | 3 seconds (`ClubScoreboard`) |
| `ShowPeriod` | `false` |

The publishable key is FSL's public browser key, not a secret. The same key is hard-coded in `fslScoreboard.js`.

## Feed quirks

The feed's `status`/`online` fields reflect the ScoreConnect box's internet connection, not whether the board itself is powered on, so "Live" can show while the board is off. To take the site out of live mode, switch off the ScoreConnect box: `online` becomes `false` (with `status` left at `live`), which the site treats as offline — no nav badge or home banner, and the page shows its empty state. Likewise the `period` field reads `H1` even with the board off, so `ClubScoreboard` hides the half/period label unless `ShowPeriod` is enabled (pending confirmation from FSL that it tracks the match).

## Tests

```powershell
dotnet test --project src\Frontend\test\SilverbridgeWeb.WebUI.ComponentTests --filter-class "*LiveScoreTests"
```
