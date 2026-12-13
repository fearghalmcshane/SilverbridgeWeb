namespace SilverbridgeWeb.MobileUI;

#pragma warning disable CA1515 // XAML-generated partial declaration requires public accessibility.

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    #pragma warning restore CA1515

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage()) { Title = "Silverbridge Mobile Spike" };
    }
}
