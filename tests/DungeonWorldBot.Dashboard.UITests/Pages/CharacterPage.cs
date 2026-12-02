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

    public ILocator EditButton => Page.GetByRole(AriaRole.Button, new() { Name = "Edit sheet" });

    /// <summary>
    /// The dialog the sheet is edited in, open or not.
    /// </summary>
    public ILocator Editor => Page.Locator("dialog#sheet-edit");

    public ILocator FormError => Editor.Locator(".form-error");

    /// <summary>
    /// One of the numbers at the top of the sheet, by its label, e.g. "Magic armor".
    /// </summary>
    public ILocator Vital(string label) =>
        Page.Locator(".hero-vitals .vital").Filter(new() { Has = Page.Locator(".tile-label", new() { HasTextRegex = new($"^\\s*{label}\\s*$") }) }).Locator("strong");

    /// <summary>
    /// A stat's score on the sheet, by its name, e.g. "STR".
    /// </summary>
    public ILocator StatValue(string name) =>
        Page.Locator("#stats .stat").Filter(new() { Has = Page.Locator(".stat-name", new() { HasText = name }) }).Locator(".stat-value");

    /// <summary>
    /// Their level, class, race and alignment, under their name.
    /// </summary>
    public ILocator Summary => Page.Locator(".hero-main > .muted");

    /// <summary>
    /// Opens the editor, fills in each field (by its name, e.g. "armor-magical") and saves, which comes back to the sheet.
    /// </summary>
    public async Task EditAsync(IReadOnlyDictionary<string, string> fields)
    {
        await EditButton.ClickAsync();
        foreach (var (name, value) in fields)
        {
            var field = Editor.Locator($"[name={name}]");
            if (await field.EvaluateAsync<string>("e => e.tagName") == "SELECT")
                await field.SelectOptionAsync(value);
            else
                await field.FillAsync(value);
        }

        await Editor.Locator(".modal-actions button.create").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<PartyPage> BackAsync()
    {
        await BackToParty.ClickAsync();
        var party = new PartyPage(Page);
        await party.WaitUntilReadyAsync();
        return party;
    }
}
