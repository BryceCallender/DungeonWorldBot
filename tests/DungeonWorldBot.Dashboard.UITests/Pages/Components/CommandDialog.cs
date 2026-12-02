using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// The one dialog every bot command runs from (CommandDialog.razor, driven by commands.js): the command's options as
/// fields, Run, and what the bot said.
/// </summary>
public class CommandDialog(IPage page)
{
    public ILocator Root => page.Locator("#command-dialog");

    public ILocator Title => Root.Locator("[data-command-title]");

    public ILocator Description => Root.Locator("[data-command-description]");

    public ILocator Error => Root.Locator("[data-command-error]");

    public ILocator Reply => Root.Locator("[data-command-reply]");

    /// <summary>
    /// The titles of the embeds the bot answered with.
    /// </summary>
    public ILocator ReplyTitles => Reply.Locator(".reply-title");

    public ILocator RunButton => Root.Locator("[data-command-submit]");

    /// <summary>
    /// The input for an option, by its name as in Discord, e.g. "form".
    /// </summary>
    public ILocator Field(string option) => Root.Locator(FieldSelector(option));

    /// <summary>
    /// The values the bot suggested for an option, as buttons to tap.
    /// </summary>
    public ILocator Suggestions(string option) =>
        Root.Locator(".field").Filter(new() { Has = page.Locator(FieldSelector(option)) }).Locator("button.suggestion");

    private static string FieldSelector(string option) => $"[name=\"o.{option}\"]";

    public async Task WaitUntilOpenAsync()
    {
        await Assertions.Expect(Root).ToBeVisibleAsync();
        await Assertions.Expect(Title).Not.ToBeEmptyAsync();
    }

    public Task FillAsync(string option, string value) => Field(option).FillAsync(value);

    /// <summary>
    /// Types into an option as a player would, a key at a time, so the bot's suggestions are asked for.
    /// </summary>
    public async Task TypeAsync(string option, string value)
    {
        await Field(option).ClickAsync();
        await Field(option).PressSequentiallyAsync(value);
    }

    public Task PickSuggestionAsync(string option, string name) =>
        Suggestions(option).Filter(new() { HasText = name }).ClickAsync();

    public Task RunAsync() => RunButton.ClickAsync();

    public async Task CloseAsync()
    {
        await Root.Locator(".modal-head [data-close-dialog]").ClickAsync();
        await Assertions.Expect(Root).ToBeHiddenAsync();
    }
}
