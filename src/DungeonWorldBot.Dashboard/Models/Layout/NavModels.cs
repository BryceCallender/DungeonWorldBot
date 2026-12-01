namespace DungeonWorldBot.Dashboard.Models.Layout;

/// <summary>
/// A link in the site's navigation.
/// </summary>
/// <param name="Href">Where it goes, relative to the base, e.g. "npcs". Empty for the party, the home page.</param>
/// <param name="Also">Other addresses that belong under it, like "character/" under the party.</param>
/// <param name="Icon">The <see cref="Components.Icon"/> it shows in the phone's tab bar, for the links there.</param>
public record NavItem(string Href, string Label, IReadOnlyList<string> Also, string? Icon = null)
{
    public NavItem(string href, string label) : this(href, label, []) { }

    /// <summary>
    /// Whether the page at <paramref name="path"/> (base-relative, without its query) is this link's or one under it.
    /// </summary>
    public bool Matches(string path) =>
        path == Href
        || (Href.Length > 0 && path.StartsWith($"{Href}/", StringComparison.OrdinalIgnoreCase))
        || Also.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Links kept together under one name, like World for the NPCs, bestiary and enemies: a menu in the top bar, and a
/// heading in the phone's More sheet.
/// </summary>
public record NavSection(string Label, IReadOnlyList<NavItem> Items)
{
    public bool Matches(string path) => Items.Any(i => i.Matches(path));
}
