# Mobile feasibility spike

This spike keeps the existing WebUI unchanged and compares two small clients against the same API:

- `SilverbridgeWeb.MobileUI`: MAUI Blazor Hybrid, a public News API reader and a Clerk OAuth/OIDC PKCE flow.
- `SilverbridgeWeb.ExpoSpike`: Expo with Clerk's native auth components, session token cache, and the same public and protected API calls.
- The existing responsive WebUI is the PWA/no-new-client baseline.

Neither mobile project is in `SilverbridgeWeb.slnx`; build them directly so the regular backend/WebUI CI does not need mobile workloads.

## MAUI

On Windows, with the .NET MAUI workload installed:

```powershell
dotnet build src/Frontend/SilverbridgeWeb.MobileUI/SilverbridgeWeb.MobileUI.csproj --framework net11.0-windows10.0.19041.0 --runtime win-x64
```

For the Android managed target:

```powershell
dotnet build src/Frontend/SilverbridgeWeb.MobileUI/SilverbridgeWeb.MobileUI.csproj --framework net11.0-android --runtime android-arm64
```

The app opens on Club news. Set the development API base URL under **Account**; it is saved in MAUI preferences and news loads automatically on subsequent launches. For the protected API check, create a public Clerk OAuth application with Authorization Code + PKCE and provide its discovery URL, client ID, and custom-scheme redirect URI. No client secret is used or stored. The app opens the system browser and sends the resulting OAuth access token to `/users/permissions` so we can determine whether this token type is accepted by the API.

The news list and article detail use the same club palette and API as the Expo spike, including paged articles, images, match scores, browser-opened videos, retry states and Android Back navigation with list-position restoration. MAUI uses a **Refresh news** button; Expo uses pull-to-refresh. Both currently use a light palette. The MAUI account controls remain a diagnostic OAuth check, not an equivalent persistent Clerk session.

Run the standalone news API tests without adding the project to the solution or CI:

```powershell
dotnet test --project .\src\Frontend\spikes\SilverbridgeWeb.MobileUI.Tests
```

The unpackaged Windows target registers `silverbridge-maui-spike` for protocol activation at startup. Close and relaunch the app after rebuilding before testing the callback.

iOS targets are included only on macOS. Android packaging and deployment require the Android SDK, ADB, and JDK 17 or later. These are now available in the local test environment.

### Android emulator and local HTTPS

The emulator does not automatically trust the host's ASP.NET development certificate. That certificate may also omit `10.0.2.2` from its valid names. Do not disable certificate validation.

For local debug builds, export only the running API's public certificate to the ignored `SilverbridgeWeb.MobileUI/Platforms/Android/aspnet-dev-cert.cer` file. From the repository root, with the API running (adjust the port as needed):

```powershell
$tcp = [System.Net.Sockets.TcpClient]::new('localhost', 7151)
$ssl = [System.Net.Security.SslStream]::new($tcp.GetStream(), $false)
try {
    $ssl.AuthenticateAsClient('localhost')
    $certificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($ssl.RemoteCertificate)
    [System.IO.File]::WriteAllBytes(
        (Join-Path $PWD 'src\Frontend\SilverbridgeWeb.MobileUI\Platforms\Android\aspnet-dev-cert.cer'),
        $certificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Cert))
}
finally {
    $ssl.Dispose()
    $tcp.Dispose()
}

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb -s emulator-5554 reverse tcp:7151 tcp:7151
dotnet build .\src\Frontend\SilverbridgeWeb.MobileUI\SilverbridgeWeb.MobileUI.csproj -t:Run --framework net11.0-android --runtime android-x64
```

Use `https://localhost:7151/` as the app's API URL. Repeat `adb reverse` after an emulator restart, and re-export/rebuild if the API certificate changes. Certificate export validates the existing host HTTPS connection and exports no private key.

Only debug builds with that local certificate file include the additional trust anchor. Release builds and debug builds without the file use Android's default trust configuration. The certificate is trusted only by the debug app, not globally on the emulator, and HTTPS hostname validation remains enabled.

API and OIDC backchannel requests time out after 20 seconds; the complete sign-in is bounded to three minutes. The screen reports progress through sign-in/token exchange and the permissions request, and surfaces timeout/cancellation errors so the buttons recover.

On the Android x64 emulator, the MAUI news list, Azurite photos, article detail, match scores and Android Back with scroll restoration were checked against the local API. The available dataset had three articles; page-two request handling is covered by the standalone tests, not a live second page. The enhanced news UI has not been tested on iOS or a physical device.

## Expo + Clerk

Copy `.env.example` to `.env` and set a development publishable key and reachable API base URL. `.env` is ignored by Git; never put a secret key in an Expo `EXPO_PUBLIC_` variable.

```powershell
Set-Location src/Frontend/spikes/SilverbridgeWeb.ExpoSpike
npm install
npm run typecheck
npm run android
```

The app uses Clerk's native AuthView/UserButton and secure session token cache. Native components are beta and require a development build, not Expo Go. The Clerk Native API is enabled for the development instance; the app must be registered before a production build. Do not register package/bundle IDs or change Clerk dashboard settings as part of this spike without approval.

After sign-in, `getToken()` is sent as a bearer token to `/users/permissions`. This specifically checks whether a Clerk session token works with the API's existing validation and permission transformation.

React DOM is explicitly pinned to the same version as Expo's React dependency; allowing a transitive peer dependency to select a newer patch causes a runtime version-mismatch error. After dependency changes, restart Metro with `npx expo start --dev-client --clear`.

### Club news UI

The Expo app opens on **Club news**, using the website's blue (`#263C9F`), yellow
(`#FCCF02`), accessible gold and light-surface palette. It is a native React Native
screen, not the Blazor UI embedded in a WebView.

- Published articles load automatically from the public API, with category, club-local
  publication date, featured photo and summary. Missing photos use a branded placeholder;
  failed image requests visibly report that the photo is unavailable.
- Pull down to refresh; use Previous/Next to browse pages of eight articles.
- Tap a card to open its full article, author, text, ordered images and match-report
  scores where present. Videos open in the device browser. Use **Back to news** or
  Android's Back button to return without losing the list's position.
- Loading, empty, unavailable and no-longer-published states are explicit. Failed
  requests offer retry; requests time out after 20 seconds and cancel on navigation.
- **Account** retains Clerk sign-in/sign-out, both permissions checks,
  and the editable development API URL. Public news does not wait for session loading.

Run `npm install` and rebuild the development client with `npm run android` once:
the news UI adds the native `react-native-safe-area-context` dependency for device
insets. First run `npx expo prebuild --platform android --no-install` to apply the
Windows native-path plugin, then use the short-path setup below when building.
The existing
development HTTPS certificate and port-forwarding requirements still apply.

Local article images use Azurite on port 10000. If API image URLs point to host
loopback, also forward it with
`adb reverse tcp:10000 tcp:10000`; this does not rewrite production image URLs.

`npm run typecheck` and `npm test` cover the typed API boundary, pagination requests,
article/media/score response validation, cancellation, timeout, Dublin dates and
the existing authentication checks. To smoke-test on an emulator with the API running:
open news, pull to refresh, open an article, return with Android Back, browse a second
page if available, and repeat the account checks. Also check a narrow display and
large system text. This spike currently uses the club's light palette only.

On 2026-12-01, the Android debug app was rebuilt and installed successfully.
Emulator checks against the running API verified the news list, local Azurite
photos, full article text, match-report teams/scores and Android Back navigation.
The list, article and signed-out account controls were also checked at 320dp
with 130% system text. The development dataset had three articles, so second-page
requests are covered by automated tests rather than a live second page.
TypeScript, Expo dependency alignment, all 12 Node tests and the agent-docs check pass.
The native build still reports upstream Kotlin/Gradle deprecation warnings.

### Windows build setup

Set `JAVA_HOME` to a JDK supported by the generated Gradle wrapper, and `ANDROID_HOME` to the Android SDK directory, in the terminal running Expo. The tested environment uses Android Studio's bundled JDK 25 with Gradle 9.4.1.

The SDK's older Ninja executable fails when native build paths exceed the Windows path limit. Use an unused drive letter to alias the **parent** `spikes` directory, then run Expo from its project subdirectory:

```powershell
subst.exe T: E:\Dev\repos\SilverbridgeWeb\src\Frontend\spikes
Set-Location T:\SilverbridgeWeb.ExpoSpike
$env:JAVA_HOME = 'C:\Program Files\Android\Android Studio\jbr'
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
$env:Path = "$env:JAVA_HOME\bin;$env:ANDROID_HOME\platform-tools;$env:Path"
npm run android
```

Do not alias the Expo project itself to a drive root: this version of Expo autolinking skips the root when searching for `package.json`. The parent-folder alias was verified through a complete Android x86_64 debug APK build; runtime auth and API checks are still separate.

The `withWindowsCodegen` prebuild plugin keeps dependency codegen tools on their
physical drive while building through a `subst` alias, and sets CMake's object-path
limit to 240 so it hashes long filenames before the bundled Ninja's 260-character
limit. Both adjustments are Windows-only. Re-run prebuild after changing plugins.

### Expo local HTTPS trust

The MAUI certificate setup does not apply to Expo. From the Expo project directory, copy the public certificate exported in the MAUI setup into an ignored local folder, then regenerate and rebuild Android:

```powershell
New-Item -ItemType Directory -Path .local -Force
Copy-Item 'E:\Dev\repos\SilverbridgeWeb\src\Frontend\SilverbridgeWeb.MobileUI\Platforms\Android\aspnet-dev-cert.cer' '.local\aspnet-dev-cert.cer'
npx expo prebuild --platform android --no-install
npm run android
```

The local config plugin puts the additional trust configuration and public certificate only in Android's debug source set. The main source set retains default platform trust; release builds do not include the certificate. No global emulator trust or certificate-validation bypass is used. Without the local certificate, prebuild warns and removes previously generated debug trust.

Use `https://localhost:7151/` and the same `adb reverse tcp:7151 tcp:7151` forwarding as MAUI. Re-export, run prebuild, and rebuild if the API certificate changes. Restarting Metro alone cannot apply native certificate-trust changes. `npm test` checks debug-only resource generation and stale-certificate cleanup.

## Verification status

The MAUI Android ARM64 and Windows x64 targets build, and the Expo TypeScript check and dependency check pass. The full solution also builds, with one Aspire AppHost SDK deprecation warning.

On 2026-12-01, manual Windows testing confirmed public news loading and a complete Clerk browser sign-in (via Google), custom-scheme callback, and public-client PKCE token exchange. The protected `/users/permissions` call accepted the OAuth access token and returned 35 permissions for the test account. Use a dedicated development OAuth application with **Public** and **Require PKCE** enabled and `silverbridge-maui-spike://callback` registered.

These results verify the tested development configurations, not general token validation or authorization correctness. Physical-device and iOS flows, automatic renewal after token expiry, long-idle/offline recovery, and server-side invalidation of already issued tokens remain unverified.

Android x64 emulator testing confirmed that an API timeout displays an error and re-enables the buttons. Public news then loaded successfully using the debug-only public certificate trust and `adb reverse` setup above. On 2026-12-01, the developer also confirmed the complete Android Clerk browser sign-in, callback, and token exchange: `/users/permissions` accepted the OAuth access token and returned 35 permissions for the test account.

On 2026-12-01, the developer confirmed Expo native Clerk sign-in on the same emulator. After building and installing the debug certificate-trust configuration, emulator UI testing verified both public news rendering and `API accepted the session token. Permissions: 35.` from the protected API check. The two certificate-resource tests, TypeScript check, Expo dependency check, and Android debug build/install passed.

## Session lifecycle comparison

The following Android emulator checks were completed on 2026-12-01. MAUI's missing lifecycle features are implementation gaps in this spike, not framework failures.

| Check | MAUI OAuth spike | Expo Clerk spike |
|---|---|---|
| Initial sign-in and protected API | Passed | Passed |
| Signed-in session after cold process restart | Not implemented: tokens are discarded after the API check | Passed, including a new protected API call |
| Force server-side token issuance and call API | Refresh-token handling not implemented | Passed with `getToken({ skipCache: true })`; 35 permissions |
| Sign out and clear displayed permissions | Not implemented | Passed; protected controls and previous success removed |
| Remain signed out after cold process restart | Not implemented | Passed |
| Automatic renewal after expiry / long-idle recovery | Not tested | Not tested |
| iOS / physical-device smoke tests | Not tested | Not tested |

The Expo fresh-token check bypasses the Clerk session-token cache; it is not an OAuth refresh-token grant or proof of automatic expiry recovery. App sign-out tests do not establish immediate rejection of previously issued JWTs or global Google/browser logout. No tokens are logged or shown.

To repeat the Expo checks:

1. Sign in, call the permissions API, then force-stop and reopen the app without clearing app data.
2. Verify `Session: signed in` and call the permissions API again.
3. Select **Request fresh token and call API**; expect `API accepted the fresh session token. Permissions: ...`.
4. Select **Sign out**; expect `Session: signed out`, no protected buttons, and no previous permissions success.
5. Force-stop and reopen again; expect the app to remain signed out.
6. Sign in again to continue other tests.

`npm test` also checks fresh-token cache bypass, missing-session handling, and rejected/malformed API responses.

**Provisional direction:** Expo currently needs less custom authentication lifecycle code because the Clerk SDK already manages the session and secure token cache. MAUI remains viable, but secure token persistence, refresh/rotation, and sign-out must be implemented and verified before an equivalent comparison. Do not select a production framework or extract shared UI solely from these Android results; retain the iOS and lifecycle gaps as decision gates in #290.

## Local API access

Use an HTTPS API endpoint reachable from the device/emulator, or an explicitly configured local development tunnel. Aspire service-discovery names are not device-reachable URLs. No endpoint is hardcoded in either client. Local API connectivity and the auth flow require an available dev/test API and device/emulator to complete the runtime checks.
