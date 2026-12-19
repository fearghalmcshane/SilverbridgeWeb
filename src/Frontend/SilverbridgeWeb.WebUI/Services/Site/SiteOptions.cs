namespace SilverbridgeWeb.WebUI.Services.Site;

/// <summary>
/// Settings that differ between the public site and the dev/test site (section <c>Site</c>).
/// </summary>
internal sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>
    /// True on the dev site that admins use for testing: shows a banner and keeps the whole site out of search engines.
    /// </summary>
    public bool IsTestSite { get; set; }

    /// <summary>
    /// Club address shown on the contact page. When it's empty, the page only offers the social channels.
    /// </summary>
    public string? ContactEmail { get; set; }
}
