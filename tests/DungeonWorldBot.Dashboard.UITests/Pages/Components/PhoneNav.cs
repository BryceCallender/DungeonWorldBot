using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// The tab bar along the bottom on a phone (TabBar.razor), in place of the top bar's links: the party, scenes and
/// sessions, Play in the middle, and More for everything else in a sheet.
/// </summary>
public class PhoneNav(IPage page)
{
    public ILocator TabBar => page.Locator("nav.tabbar");

    public ILocator Tab(string label) => TabBar.GetByRole(AriaRole.Link, new() { Name = label });

    public ILocator PlayTab => TabBar.Locator(".tab-play");

    public ILocator MoreButton => TabBar.Locator("[data-open-dialog=site-more]");

    public ILocator MoreSheet => page.Locator("dialog#site-more");

    public ILocator MoreLink(string label) => MoreSheet.GetByRole(AriaRole.Link, new() { Name = label, Exact = true });

    public async Task OpenMoreAsync()
    {
        await MoreButton.ClickAsync();
        await Assertions.Expect(MoreSheet).ToBeVisibleAsync();
    }
}
