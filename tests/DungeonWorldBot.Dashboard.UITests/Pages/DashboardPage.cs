using DungeonWorldBot.Dashboard.UITests.Pages.Components;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// What every page of the dashboard has: the top bar (MainLayout), the Play button and its panel, the command dialog and
/// the Do anything palette.
/// </summary>
public abstract class DashboardPage(IPage page)
{
    protected IPage Page { get; } = page;

    /// <summary>
    /// The page's address, relative to the dashboard, e.g. "actions".
    /// </summary>
    protected abstract string Path { get; }

    public CommandDialog CommandDialog => new(Page);

    public PlayPanel PlayPanel => new(Page);

    public CommandPalette Palette => new(Page);

    /// <summary>
    /// The tab bar and its More sheet, shown in place of the top bar's links on a phone.
    /// </summary>
    public PhoneNav PhoneNav => new(Page);

    /// <summary>
    /// Who's signed in, as the top bar shows them.
    /// </summary>
    public ILocator SignedInAs => Page.Locator(".topbar .viewer .me");

    // The top bar's; the phone's tab bar is called Main too
    public ILocator MainNav => Page.Locator(".topbar nav.site-nav");

    public async Task GoToAsync()
    {
        await Page.GotoAsync(Path);
        await WaitUntilReadyAsync();
    }

    /// <summary>
    /// Once the page's scripts are running, which the buttons they wire up need.
    /// </summary>
    public Task WaitUntilReadyAsync() => Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    /// <summary>
    /// Opens the Play panel, unless it's open already: docked beside the page on a wide screen, it opens itself again
    /// on each page once it's been opened.
    /// </summary>
    public async Task<PlayPanel> OpenPlayAsync()
    {
        // The floating button every page has; the party page and the phone tab bar have their own too
        if (!await PlayPanel.Root.IsVisibleAsync())
            await Page.Locator("button.quick-launch").ClickAsync();
        await PlayPanel.WaitUntilLoadedAsync();
        return PlayPanel;
    }

    /// <summary>
    /// Opens Do anything from the keyboard, as ⌘K or Ctrl+K.
    /// </summary>
    public async Task<CommandPalette> OpenPaletteAsync()
    {
        await Page.Keyboard.PressAsync("ControlOrMeta+k");
        await Assertions.Expect(Palette.Root).ToBeVisibleAsync();
        return Palette;
    }

    /// <summary>
    /// One of the top bar's menus, like World (NavMenu.razor, a details that opens without any script).
    /// </summary>
    public ILocator Menu(string label) => MainNav.Locator("details.nav-menu").Filter(new() { Has = Page.Locator("summary", new() { HasText = label }) });

    public async Task OpenMenuAsync(string label)
    {
        await Menu(label).Locator("summary").ClickAsync();
        await Assertions.Expect(Menu(label)).ToHaveAttributeAsync("open", "");
    }

    /// <summary>
    /// Follows a link in the top bar by its words, opening its menu first when it's in one (like Rules → Rulebook).
    /// </summary>
    public async Task NavigateAsync(string link, string? menu = null)
    {
        if (menu is not null)
            await OpenMenuAsync(menu);
        await MainNav.GetByRole(AriaRole.Link, new() { Name = link, Exact = true }).ClickAsync();
        await WaitUntilReadyAsync();
    }
}
