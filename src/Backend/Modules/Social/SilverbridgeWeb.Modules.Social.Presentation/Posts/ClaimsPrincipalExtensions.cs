using System.Security.Claims;

namespace SilverbridgeWeb.Modules.Social.Presentation.Posts;

internal static class ClaimsPrincipalExtensions
{
    internal static string GetDisplayName(this ClaimsPrincipal claims) =>
        claims.FindFirst("display_name")?.Value is { Length: > 0 } name ? name : "Club member";
}
