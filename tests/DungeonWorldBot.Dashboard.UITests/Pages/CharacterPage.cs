using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// A character's sheet, reached from the party.
/// </summary>
public class CharacterPage(IPage page, string name) : DashboardPage(page)
{
    protected override string Path => $"character/{Name.ToLowerInvariant().Replace(' ', '-')}";

    public string Name { get; } = name;

    public ILocator BackToParty => Page.Locator("a.back");

    /// <summary>
    /// The sheet's sections, by the jump links down its side.
    /// </summary>
    public ILocator Sections => Page.GetByRole(AriaRole.Navigation, new() { Name = "Sheet" }).GetByRole(AriaRole.Link);

    public async Task<PartyPage> BackAsync()
    {
        await BackToParty.ClickAsync();
        var party = new PartyPage(Page);
        await party.WaitUntilReadyAsync();
        return party;
    }
}
