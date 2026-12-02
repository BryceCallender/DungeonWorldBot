using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// Do anything (CommandPalette.razor, driven by palette.js): search the bot's commands, the party and the site's pages,
/// and open one.
/// </summary>
public class CommandPalette(IPage page)
{
    public ILocator Root => page.Locator("#command-palette");

    public ILocator Search => Root.Locator("[data-palette-input]");

    public ILocator Results => Root.Locator(".palette-row");

    public ILocator Result(string text) => Results.Filter(new() { HasText = text });

    public Task SearchAsync(string text) => Search.FillAsync(text);

    public Task ChooseAsync(string text) => Result(text).First.ClickAsync();

    /// <summary>
    /// Opens the first result with the keyboard, as Enter does.
    /// </summary>
    public Task ChooseFirstAsync() => Search.PressAsync("Enter");

    public async Task CloseAsync()
    {
        await Search.PressAsync("Escape");
        await Assertions.Expect(Root).ToBeHiddenAsync();
    }
}
