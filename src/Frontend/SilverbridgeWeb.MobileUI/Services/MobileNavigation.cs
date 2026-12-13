namespace SilverbridgeWeb.MobileUI.Services;

internal sealed class MobileNavigation
{
    public Func<Task>? GoBackAsync { get; set; }

    public bool TryGoBack()
    {
        if (GoBackAsync is null)
        {
            return false;
        }

        _ = GoBackAsync();
        return true;
    }
}
