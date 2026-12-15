using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// What the viewer can do right now, from the Play button on every page (QuickActions and QuickActionsPanel): who
/// they're playing, their moves, the dice, and everything else folded away.
/// </summary>
public class PlayPanel(IPage page)
{
    public ILocator Root => page.Locator("#quick-actions");

    public ILocator Panel => Root.Locator("[data-quick-panel]");

    /// <summary>
    /// The fight the character played is in, if they're in one.
    /// </summary>
    public FightStrip Fight => new(Panel);

    /// <summary>
    /// Who's being played, linking to their sheet.
    /// </summary>
    public ILocator Playing => Panel.Locator(".quick-name");

    /// <summary>
    /// Everything in their moves section, class mechanics like Shapeshifting first.
    /// </summary>
    public ILocator Moves => Panel.Locator(".play-moves button[data-run-command]");

    /// <summary>
    /// The moves rolled with 2d6 (/move ...), each opening a move sheet.
    /// </summary>
    public ILocator RolledMoves => Panel.Locator(".play-moves button[data-run-command^=\"move \"]");

    /// <summary>
    /// What the dice rolled from the panel came to, as the bot said.
    /// </summary>
    public ILocator DiceResult => Root.Locator("[data-quick-result]");

    public ILocator EverythingElse => Panel.Locator("details.quick-rest");

    /// <summary>
    /// The box above the panel that narrows it to the commands typed.
    /// </summary>
    public ILocator Filter => Root.Locator("[data-quick-filter]");

    /// <summary>
    /// Every command tile showing, moves and everything else alike, in the order they're shown.
    /// </summary>
    public ILocator ShownCommands => Panel.Locator("button.command.runnable").Filter(new() { Visible = true });

    /// <summary>
    /// The commands folded under Everything else, showing or not.
    /// </summary>
    public ILocator EverythingElseCommands => EverythingElse.Locator("button.command.runnable");

    /// <summary>
    /// Said when nothing matches what's in the filter box.
    /// </summary>
    public ILocator NoMatches => Panel.Locator("[data-quick-none]");

    /// <summary>
    /// The six stats to roll +stat from.
    /// </summary>
    public ILocator Stats => Panel.Locator(".quick-stats");

    public Task FilterAsync(string text) => Filter.FillAsync(text);

    public ILocator Die(string die) => Panel.Locator($".quick-dice button[data-run-pick=\"{die}\"]");

    public ILocator TwoD6 => Panel.Locator(".quick-dice .quick-2d6");

    /// <summary>
    /// Who to play as, with sign-in off.
    /// </summary>
    public ILocator PlayAs => Root.Locator("[data-quick-as]");

    /// <summary>
    /// The commands in the panel from a group, like "jar" for /jar ..., whether showing or folded under Everything else.
    /// </summary>
    public ILocator CommandsIn(string group) => Panel.Locator($"[data-run-command^=\"{group} \"]");

    /// <summary>
    /// What the DM sees in place of a character.
    /// </summary>
    public ILocator DMCommands => Panel.Locator(".guide-commands button[data-run-command]");

    /// <summary>
    /// Plays as someone else, by their name as listed, and waits for their panel.
    /// </summary>
    public async Task PlayAsAsync(string who)
    {
        await PlayAs.SelectOptionAsync(new SelectOptionValue { Label = who });
        if (who != "The DM")
            await Assertions.Expect(Playing).ToHaveTextAsync(who);
        else
            await Assertions.Expect(Playing).ToHaveCountAsync(0);
    }

    public async Task WaitUntilLoadedAsync()
    {
        await Assertions.Expect(Root).ToBeVisibleAsync();
        await Assertions.Expect(Panel).ToBeVisibleAsync();
    }

    public Task RollAsync(string die) => Die(die).ClickAsync();

    public async Task CloseAsync()
    {
        await Root.Locator(".modal-head [data-close-dialog]").ClickAsync();
        await Assertions.Expect(Root).ToBeHiddenAsync();
    }
}
