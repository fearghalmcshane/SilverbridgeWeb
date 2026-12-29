namespace SilverbridgeWeb.Modules.Coaching.Presentation;

internal static class Permissions
{
    internal const string ReadLibrary = "coaching:read";
    internal const string WriteLibrary = "coaching:write";

    /// <summary>Approve, change and archive what every coach sees.</summary>
    internal const string ManageLibrary = "coaching:manage";
}
