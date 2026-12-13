using Foundation;

namespace SilverbridgeWeb.MobileUI;

#pragma warning disable CA1515

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

#pragma warning restore CA1515
