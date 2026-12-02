using DungeonWorldBot.Dashboard.UITests.Pages.Components;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// Who's with the party: a list of NPCs and one in full, and for whoever runs the game, adding, editing and sending them
/// away. Changes are plain form posts that write to the game.
/// </summary>
public class NpcsPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "npcs";

    public ListDetail List => new(Page.Locator("main"));

    public ILocator NewButton => Page.GetByRole(AriaRole.Button, new() { Name = "+ New NPC" });

    /// <summary>
    /// An NPC's card, shown in full.
    /// </summary>
    public ILocator Card(string name) => Page.Locator(".ld-details .desk-card").Filter(new() { Has = Page.Locator("h2", new() { HasText = name }) });

    public async Task AddAsync(string name, string role, int maxHP)
    {
        await NewButton.ClickAsync();
        var dialog = Page.Locator("dialog#npc-new");
        await dialog.Locator("[name=name]").FillAsync(name);
        await dialog.Locator("[name=role]").FillAsync(role);
        await dialog.Locator("[name=maxHp]").FillAsync(maxHP.ToString());
        await SubmitAsync(dialog);
    }

    public async Task RenameAsync(string name, string to)
    {
        await List.OpenAsync(name);
        await Card(name).GetByRole(AriaRole.Button, new() { Name = "Edit" }).ClickAsync();
        var dialog = Page.Locator("dialog[open]");
        await dialog.Locator("[name=name]").FillAsync(to);
        await SubmitAsync(dialog);
    }

    public async Task SendAwayAsync(string name)
    {
        await List.OpenAsync(name);
        await Card(name).GetByRole(AriaRole.Button, new() { Name = "Send away" }).ClickAsync();
        await SubmitAsync(Page.Locator("dialog[open]"));
    }

    // A form post, which comes back to the page
    private async Task SubmitAsync(ILocator dialog)
    {
        await dialog.Locator(".modal-actions button.create").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
