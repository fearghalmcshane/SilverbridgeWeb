using System.Security.Claims;
using SilverbridgeWeb.Common.Infrastructure.Authentication;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Library;

internal static class CoachingActorExtensions
{
    public static CoachingActor ToCoachingActor(this ClaimsPrincipal claims) => new(
        claims.GetUserId(),
        claims.FindFirst(CustomClaims.DisplayName)?.Value is { Length: > 0 } name ? name : "Coach",
        claims.GetPermissions().Contains(Permissions.ManageLibrary));
}
