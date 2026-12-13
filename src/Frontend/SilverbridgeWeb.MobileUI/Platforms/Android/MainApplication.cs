using Android.App;
using Android.Runtime;

namespace SilverbridgeWeb.MobileUI;

#pragma warning disable CA1515

[Application]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

#pragma warning restore CA1515
