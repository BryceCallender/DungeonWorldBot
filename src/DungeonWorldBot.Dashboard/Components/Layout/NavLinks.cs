using Microsoft.AspNetCore.Components;

namespace DungeonWorldBot.Dashboard.Components.Layout;

/// <summary>
/// Small helpers the navigation's components share.
/// </summary>
public static class NavLinks
{
    /// <summary>
    /// The class that lights up the current page's link or menu.
    /// </summary>
    public static string? Active(bool current) => current ? "active" : null;

    /// <summary>
    /// The open page's address, base-relative and without its query or fragment, as <see cref="Models.Layout.NavItem"/>
    /// matches it: "character/zephyr" for /character/zephyr?tab=moves.
    /// </summary>
    public static string PathOf(NavigationManager nav)
    {
        var path = nav.ToBaseRelativePath(nav.Uri);
        var end = path.IndexOfAny(['?', '#']);
        return end < 0 ? path : path[..end];
    }
}
