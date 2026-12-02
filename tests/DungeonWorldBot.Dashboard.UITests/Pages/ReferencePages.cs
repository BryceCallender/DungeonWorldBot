using DungeonWorldBot.Dashboard.UITests.Pages.Components;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// Every move and spell to look up, searched as it's typed and narrowed by kind, each with a button to roll it.
/// </summary>
public class RulesPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "rules";

    public ListDetail List => new(Page.Locator("[data-rulebook]"));

    public ILocator Search => Page.Locator("[data-rule-search]");

    /// <summary>
    /// "312 rules", how many match.
    /// </summary>
    public ILocator Count => Page.Locator("[data-rule-count]");

    public ILocator NothingMatches => Page.Locator("[data-rule-none]");

    public ILocator Kind(string label) => Page.Locator("[data-rule-kind]", new() { HasText = label });

    /// <summary>
    /// The button on the rule shown, to roll it.
    /// </summary>
    public ILocator RollButton => List.Shown.Locator("button[data-run-command]");

    public Task SearchAsync(string text) => Search.FillAsync(text);

    public async Task<int> CountAsync() => int.Parse((await Count.InnerTextAsync()).Split(' ')[0]);
}

/// <summary>
/// Every class, by the book they're from, each opening its sheet.
/// </summary>
public class ClassesPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "classes";

    public ILocator Classes => Page.Locator("a.lookup-card");

    public ILocator Class(string name) => Classes.Filter(new() { HasText = name });

    public async Task OpenAsync(string name)
    {
        await Class(name).First.ClickAsync();
        await WaitUntilReadyAsync();
    }
}

/// <summary>
/// The databases' tables, each to browse and change directly, for admins only (or anyone, with sign-in off).
/// </summary>
public class AdminPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "admin";

    public ILocator Tables => Page.Locator("a.admin-table-link");

    public ILocator OnlyAdmins => Page.GetByText("Only admins can change the databases.");

    public ILocator Rows => Page.Locator(".admin-grid tbody tr");

    public async Task OpenTableAsync(string name)
    {
        await Tables.Filter(new() { HasText = name }).First.ClickAsync();
        await WaitUntilReadyAsync();
    }
}
