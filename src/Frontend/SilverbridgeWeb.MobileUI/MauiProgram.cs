using Microsoft.Extensions.Logging;
using SilverbridgeWeb.MobileUI.Services;

namespace SilverbridgeWeb.MobileUI;

internal static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton(_ => new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        });
        builder.Services.AddSingleton<PublicApiClient>();
        builder.Services.AddSingleton<MobileNavigation>();
        builder.Services.AddSingleton<ClerkOidcService>();
        builder.Services.AddSingleton<MauiOidcBrowser>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
