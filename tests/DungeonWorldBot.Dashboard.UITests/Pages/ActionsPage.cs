using DungeonWorldBot.Dashboard.UITests.Pages.Components;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// Every command the bot has, grouped as in Discord, each opening the command dialog.
/// </summary>
public class ActionsPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "actions";

    public ILocator Groups => Page.Locator("section.action-group");

    /// <summary>
    /// The commands that are showing, past the filter and what the viewer's character has.
    /// </summary>
    public ILocator VisibleCommands => Page.Locator(".action-list button[data-run-command]:visible");

    public ILocator Filter => Page.Locator("[data-filter-scope] input[type=search]");

    public ILocator Command(string path) => Page.Locator($".action-list button[data-run-command=\"{path}\"]");

    public Task FilterAsync(string text) => Filter.FillAsync(text);

    /// <summary>
    /// Who commands run as, with sign-in off. Picking someone leaves only the commands that are theirs.
    /// </summary>
    public ILocator ActAs => Page.Locator("[data-act-as]");

    /// <summary>
    /// The commands in a group, like "spell" for /spell ..., that are for whoever's acting.
    /// </summary>
    public ILocator TheirCommandsIn(string group) => Page.Locator($"section.action-group[id=\"{group}\"] .action-list > li:not(.not-theirs)");

    public ILocator Group(string group) => Page.Locator($"section.action-group[id=\"{group}\"]");

    /// <summary>
    /// The groups that are someone else's, hidden for whoever's acting.
    /// </summary>
    public ILocator NotTheirGroups => Page.Locator("section.action-group.not-theirs");

    /// <summary>
    /// Picks who to act as by their name as listed, e.g. "Fern" or "The DM".
    /// </summary>
    public Task ActAsAsync(string who) => ActAs.SelectOptionAsync(new SelectOptionValue { Label = who });

    /// <summary>
    /// Opens a command by its path, as in Discord without the slash, e.g. "shapeshift into".
    /// </summary>
    public async Task<CommandDialog> OpenCommandAsync(string path)
    {
        await Command(path).ClickAsync();
        await CommandDialog.WaitUntilOpenAsync();
        return CommandDialog;
    }
}
