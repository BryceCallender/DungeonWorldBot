using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The admin pages, open to anyone with sign-in off: the databases' tables, each to browse.
/// </summary>
public class AdminTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    [Fact]
    public async Task ListsTheTables_AndBrowsesOne()
    {
        var admin = await OpenAsync(p => new AdminPage(p));

        Assert.True(await admin.Tables.CountAsync() > 5, "Expected the databases' tables");
        await admin.OpenTableAsync("Characters");

        Assert.True(await admin.Rows.CountAsync() >= GameSeed.Party.Count, "Expected a row for each character");
        await Expect(Page.Locator("main")).ToContainTextAsync(GameSeed.Druid.Name);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task Health_Opens()
    {
        var response = await Page.GotoAsync("health");

        Assert.True(response?.Ok);
        await Expect(Page.Locator("main h1, main h2").First).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }
}

/// <summary>
/// A player who isn't an admin can't change the databases directly.
/// </summary>
public class AdminPlayerTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task APlayer_IsToldTheyCant_AndSeesNoTables()
    {
        var admin = await OpenAsync(p => new AdminPage(p));

        await Expect(admin.OnlyAdmins).ToBeVisibleAsync();
        await Expect(admin.Tables).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task APlayer_HasNoAdminMenu()
    {
        var party = await OpenPartyAsync();

        await Expect(party.Menu("World")).ToHaveCountAsync(1);
        await Expect(party.Menu("Admin")).ToHaveCountAsync(0);
    }
}
