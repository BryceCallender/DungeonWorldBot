using System.Text.RegularExpressions;
using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The rules to look things up in: the rulebook's search and kinds, and the classes.
/// </summary>
public class ReferenceTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task Searching_NarrowsTheRules_AndOpensTheBestMatch()
    {
        var rules = await OpenAsync(p => new RulesPage(p));
        var all = await rules.CountAsync();

        await rules.SearchAsync("hack and slash");

        await Expect(rules.Count).Not.ToHaveTextAsync($"{all} rules");
        Assert.InRange(await rules.CountAsync(), 1, all - 1);
        await Expect(rules.List.Shown.Locator("h2")).ToHaveTextAsync(new Regex("Hack and Slash", RegexOptions.IgnoreCase));
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task SearchingForNothing_SaysSo()
    {
        var rules = await OpenAsync(p => new RulesPage(p));

        await rules.SearchAsync("zzzz no such rule");

        await Expect(rules.NothingMatches).ToBeVisibleAsync();
        await Expect(rules.Count).ToHaveTextAsync("0 rules");
    }

    [Fact]
    public async Task AKind_NarrowsTheRules_AndAllBringsThemBack()
    {
        var rules = await OpenAsync(p => new RulesPage(p));
        var all = await rules.CountAsync();
        var kinds = Page.Locator("[data-rule-kind]:not([data-rule-kind=''])");

        await kinds.First.ClickAsync();
        await Expect(kinds.First).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.InRange(await rules.CountAsync(), 1, all - 1);

        await rules.Kind("All").ClickAsync();
        await Expect(rules.Count).ToHaveTextAsync($"{all} rules");
    }

    [Fact]
    public async Task AMove_RollsFromTheRulebook()
    {
        var rules = await OpenAsync(p => new RulesPage(p));
        await rules.SearchAsync("hack and slash");

        await rules.RollButton.First.ClickAsync();

        await rules.CommandDialog.WaitUntilOpenAsync();
        await Expect(rules.CommandDialog.RunButton).ToContainTextAsync("Roll");
    }

    [Fact]
    public async Task Classes_ListEveryClass_EachOpeningItsSheet()
    {
        var classes = await OpenAsync(p => new ClassesPage(p));

        Assert.True(await classes.Classes.CountAsync() >= GameSeed.Party.Select(c => c.Class).Distinct().Count());
        await classes.OpenAsync("Wizard");

        await Expect(Page).ToHaveTitleAsync(new Regex("^Wizard"));
        await Expect(Page.Locator("main")).ToContainTextAsync("Cast a Spell");
        Assert.Empty(ScriptErrors);
    }
}
