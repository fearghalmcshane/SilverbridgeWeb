using MudBlazor;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.Services;

internal static class SocialPostDisplay
{
    public static string LabelFor(SocialPostStatus status) => status switch
    {
        SocialPostStatus.Drafting => "Writing draft",
        SocialPostStatus.DraftFailed => "Draft failed",
        SocialPostStatus.Drafted => "Ready for review",
        SocialPostStatus.Approved => "Approved",
        SocialPostStatus.Rejected => "Rejected",
        _ => status.ToString()
    };

    public static Color ColorFor(SocialPostStatus status) => status switch
    {
        SocialPostStatus.Drafting => Color.Info,
        SocialPostStatus.DraftFailed => Color.Error,
        SocialPostStatus.Drafted => Color.Primary,
        SocialPostStatus.Approved => Color.Success,
        _ => Color.Default
    };

    public static string IconFor(SocialChannel channel) => channel switch
    {
        SocialChannel.Facebook => Icons.Custom.Brands.Facebook,
        SocialChannel.Instagram => Icons.Custom.Brands.Instagram,
        SocialChannel.WhatsApp => Icons.Custom.Brands.WhatsApp,
        _ => Icons.Material.Outlined.Share
    };
}
