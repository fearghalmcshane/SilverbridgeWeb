namespace SilverbridgeWeb.Modules.Users.Presentation;

internal static class Permissions
{
    internal const string GetUser = "users:read";
    internal const string ModifyUser = "users:update";
    internal const string ModifyRoles = "users:roles:update";

    /// <summary>Add and remove the Coach role, and no other.</summary>
    internal const string ManageCoaches = "users:coaches:manage";
}
