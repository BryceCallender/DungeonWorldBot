using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// A list down the side and one of its items in full beside it (ListDetail.razor, driven by app.js), as for NPCs,
/// enemies and the rulebook.
/// </summary>
/// <param name="root">The page, or the part of it the list is in when a page has more than one.</param>
public class ListDetail(ILocator root)
{
    public ILocator Root => root.Locator("[data-list-detail]").First;

    /// <summary>
    /// The items listed, those filtered out included.
    /// </summary>
    public ILocator Items => Root.Locator(".ld-item");

    public ILocator VisibleItems => Root.Locator(".ld-item:visible");

    public ILocator Item(string title) => Items.Filter(new() { Has = Root.Page.Locator(".ld-title", new() { HasText = title }) });

    /// <summary>
    /// The item shown in full.
    /// </summary>
    public ILocator Shown => Root.Locator(".ld-details > [data-shown]");

    /// <summary>
    /// The item marked as the one shown, in the list.
    /// </summary>
    public ILocator Current => Root.Locator(".ld-item[aria-current=true]");

    public async Task OpenAsync(string title)
    {
        await Item(title).ClickAsync();
        await Assertions.Expect(Current).ToContainTextAsync(title);
    }
}
