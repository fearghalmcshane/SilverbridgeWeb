using SilverbridgeWeb.MobileUI.Services;

namespace SilverbridgeWeb.MobileUI;

#pragma warning disable CA1515 // XAML-generated partial declaration requires public accessibility.

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    protected override bool OnBackButtonPressed()
    {
        return (Handler?.MauiContext?.Services.GetService<MobileNavigation>()?.TryGoBack() ?? false) ||
            base.OnBackButtonPressed();
    }

	#pragma warning restore CA1515
}
