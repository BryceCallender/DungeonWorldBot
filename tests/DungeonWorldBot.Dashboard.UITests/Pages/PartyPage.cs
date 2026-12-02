using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// The home page: tonight's game, who needs attention, and a card for each of the party.
/// </summary>
public class PartyPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "";

    public ILocator Members => Page.Locator(".party .member");

    public ILocator NeedsAttention => Page.Locator("section.attention");

    /// <summary>
    /// Tonight's game, or the last one between sessions (TonightCard).
    /// </summary>
    public ILocator Tonight => Page.Locator("section.tonight");

    public ILocator TonightTitle => Tonight.Locator(".tonight-title");

    /// <summary>
    /// The live dot in the top bar, lit while the page is getting the bot's changes as they happen.
    /// </summary>
    public ILocator LiveDot => Page.Locator(".topbar .live .live-dot");

    public ILocator Member(string name) => Members.Filter(new() { Has = Page.Locator(".member-name", new() { HasText = name }) });

    public async Task<CharacterPage> OpenCharacterAsync(string name)
    {
        await Member(name).ClickAsync();
        var sheet = new CharacterPage(Page, name);
        await sheet.WaitUntilReadyAsync();
        return sheet;
    }
}
