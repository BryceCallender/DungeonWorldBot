using DungeonWorldBot.Dashboard.Models.Auth;
using DungeonWorldBot.Dashboard.Models.Layout;

namespace DungeonWorldBot.Dashboard.Services.Shared;

/// <summary>
/// The site's navigation: the party and scenes as links of their own, and the rest in menus by what they're for. The
/// top bar shows them on a computer; on a phone the tab bar has the party, scenes and sessions, and its More sheet the
/// rest, so both list the same.
/// </summary>
public static class SiteNav
{
    /// <summary>
    /// The game as it's played: the party, and where they are.
    /// </summary>
    public static IReadOnlyList<NavItem> Main { get; } =
    [
        new("", "Party", ["character/"], "party"),
        new("scenes", "Scenes", ["scene/", "canvas", "fight/"], "map"),
    ];

    /// <summary>
    /// The phone's tab bar: the main links, then the sessions, lit on any of their pages (see <see cref="Sessions"/>).
    /// </summary>
    public static IReadOnlyList<NavItem> PhoneTabs { get; } =
        [.. Main, new("sessions", "Sessions", ["session/", "stats", "journey"], "calendar")];

    /// <summary>
    /// The three ways of looking back over the game: the nights one by one, the dice across all of them, and the
    /// journey on its map.
    /// </summary>
    public static NavSection Sessions { get; } =
        new("Sessions", [new("sessions", "Sessions", ["session/"]), new("stats", "Dice stats"), new("journey", "Journey")]);

    /// <summary>
    /// The rules to look things up in.
    /// </summary>
    public static NavSection Rules { get; } =
        new("Rules", [new("rules", "Rulebook"), new("moves", "Moves"), new("spells", "Spells"), new("classes", "Classes", ["subclasses/"])]);

    /// <summary>
    /// Who the party meets and fights, with the DM's own page for looking after who they fight.
    /// </summary>
    public static NavSection World(Viewer viewer) =>
        new("World", [new("npcs", "NPCs"), new("bestiary", "Bestiary"), .. EnemiesFor(viewer)]);

    /// <summary>
    /// The top bar's menus: the sessions, the world, the rules, and for admins the bot itself.
    /// </summary>
    public static IReadOnlyList<NavSection> Menus(Viewer viewer)
    {
        List<NavSection> menus = [Sessions, World(viewer), Rules];
        if (viewer.CanAdminister)
            menus.Add(new("Admin", [new("health", "Health"), new("admin", "Databases")]));
        return menus;
    }

    /// <summary>
    /// What the phone's More sheet lists: every command, then each menu.
    /// </summary>
    public static IReadOnlyList<NavSection> More(Viewer viewer) =>
        [new("Play", [new("actions", "All commands")]), .. Menus(viewer)];

    private static IEnumerable<NavItem> EnemiesFor(Viewer viewer) =>
        viewer.CanRunGame ? [new NavItem("enemies", "Enemies")] : [];
}
