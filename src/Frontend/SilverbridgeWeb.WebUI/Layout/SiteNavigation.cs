using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;
using SilverbridgeWeb.WebUI.Services.Authorization;

namespace SilverbridgeWeb.WebUI.Layout;

/// <summary>
/// The site links, shared by the desktop bar (<see cref="DesktopNav"/>) and the mobile drawer (<see cref="NavMenu"/>).
/// </summary>
internal static class SiteNavigation
{
    internal static NavigationItem News { get; } = new("News", "/news", Icons.Material.Filled.Article);

    internal static NavigationItem Fixtures { get; } = new("Fixtures & results", "/fixtures", Icons.Material.Filled.CalendarMonth);

    internal static IReadOnlyList<NavigationGroup> GetGroups(bool canViewBookings, IReadOnlyList<string> roles) =>
    [
        new("Facilities", Icons.Material.Filled.Domain,
        [
            Gym,
            ClubKeeley,
            .. canViewBookings
                ? [new NavigationItem("Facility bookings", "/facility-bookings", Icons.Material.Filled.CalendarMonth)]
                : Array.Empty<NavigationItem>()
        ]),
        new("Our club", Icons.Material.Filled.Groups,
        [
            new("Committee", "/committee", Icons.Material.Filled.Contacts),
            new("Get involved", "/involved", Icons.Material.Filled.People),
            new("Contact us", "/contact", Icons.Material.Filled.ContactSupport)
        ]),
        new("Club links", Icons.Material.Filled.OpenInNew,
        [
            ClubLotto,
            OneillsShop,
            new("PlayrFit shop", "https://playr-fit.com/collections/silverbridge-clg", Icons.Material.Filled.ShoppingBag, IsExternal: true)
        ]),
        .. GetCoachingItems(roles) is { Count: > 0 } coachingItems
            ? [new NavigationGroup("Coaching", Icons.Material.Filled.Sports, coachingItems)]
            : Array.Empty<NavigationGroup>(),
        .. GetAdminItems(roles) is { Count: > 0 } adminItems
            ? [new NavigationGroup("Admin", Icons.Material.Filled.AdminPanelSettings, adminItems)]
            : Array.Empty<NavigationGroup>()
    ];

    /// <summary>Cosmetic only: the pages and the API check access themselves.</summary>
    private static List<NavigationItem> GetCoachingItems(IReadOnlyList<string> roles)
    {
        bool canManage = roles.Contains(AppRoles.Administrator, StringComparer.Ordinal) ||
            roles.Contains(AppRoles.CoachingOfficer, StringComparer.Ordinal);
        List<NavigationItem> items = [];

        if (canManage || roles.Contains(AppRoles.Coach, StringComparer.Ordinal))
        {
            items.Add(new("Drills", "/coaching/drills", Icons.Material.Filled.SportsScore));
            items.Add(new("Sessions", "/coaching/sessions", Icons.Material.Filled.EventNote));
            items.Add(new("Resources", "/coaching/resources", Icons.Material.Filled.MenuBook));
        }

        if (canManage)
        {
            items.Add(new("Coaches", "/coaching/coaches", Icons.Material.Filled.Groups));
        }

        return items;
    }

    /// <summary>Cosmetic only: the pages and the API check access themselves.</summary>
    private static List<NavigationItem> GetAdminItems(IReadOnlyList<string> roles)
    {
        bool isAdmin = roles.Contains(AppRoles.Administrator, StringComparer.Ordinal);
        List<NavigationItem> items = [];

        if (isAdmin || roles.Contains(AppRoles.CommunicationsOfficer, StringComparer.Ordinal))
        {
            items.Add(new("Manage news", "/admin/news", Icons.Material.Filled.Feed, Match: NavLinkMatch.All));
            items.Add(new("News categories", "/admin/news/categories", Icons.Material.Filled.Category));
            items.Add(new("Social posts", "/admin/social", Icons.Material.Filled.Campaign));
        }

        if (isAdmin || roles.Contains(AppRoles.Treasurer, StringComparer.Ordinal))
        {
            items.Add(new("Payments", "/admin/payments", Icons.Material.Filled.Payments));
        }

        if (isAdmin)
        {
            items.Add(new("User management", "/admin/users", Icons.Material.Filled.ManageAccounts));
        }

        return items;
    }

    internal static NavigationItem Gym { get; } = new("Gym", "/gym", Icons.Material.Filled.FitnessCenter);

    internal static NavigationItem ClubKeeley { get; } = new("Club Keeley", "/clubkeeley", Icons.Material.Filled.WorkspacePremium);

    internal static NavigationItem ClubLotto { get; } =
        new("Club lotto", "https://silverbridge.clubzap.com/draws", Icons.Material.Filled.ConfirmationNumber, IsExternal: true);

    internal static NavigationItem OneillsShop { get; } =
        new("O'Neills shop", "https://www.oneills.com/uk_en/shop-by-team/gaa/ireland/silverbridge-harps.html", Icons.Material.Filled.ShoppingBag, IsExternal: true);
}

internal sealed record NavigationItem(string Title, string Href, string Icon, bool IsExternal = false, NavLinkMatch Match = NavLinkMatch.Prefix);

internal sealed record NavigationGroup(string Title, string Icon, IReadOnlyList<NavigationItem> Items);
