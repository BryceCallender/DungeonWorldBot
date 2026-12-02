using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The fight going on, as a player in it sees it: the Play panel turns to fight mode, with the enemies as they look and
/// a tap for each hit taken.
/// </summary>
public class FightTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task InAFight_ThePlayPanelShowsIt_EnemiesByHowTheyLook()
    {
        var party = await OpenPartyAsync();

        var fight = (await party.OpenPlayAsync()).Fight;

        await Expect(fight.Name).ToHaveTextAsync(GameSeed.LiveFight);
        await Expect(fight.Enemies).ToHaveCountAsync(GameSeed.LiveEnemies.Count);
        // A player sees how hurt each looks, never its HP
        await Expect(fight.Conditions).ToHaveCountAsync(GameSeed.LiveEnemies.Count);
        await Expect(fight.HealthBars).ToHaveCountAsync(0);
        await Expect(fight.Latest).ToContainTextAsync(GameSeed.Fighter.Name);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task TakingAHit_RunsCharacterDamage_AsThem()
    {
        var party = await OpenPartyAsync();
        var fight = (await party.OpenPlayAsync()).Fight;

        await fight.TakeHitAsync(2);

        var asked = await RanAsync("character damage");
        Assert.Equal(GameSeed.Druid.ID, asked.UserID);
        Assert.Contains("2", asked.Options.Values);
        // The panel comes back once the bot's done, still in the fight
        await Expect(fight.Name).ToHaveTextAsync(GameSeed.LiveFight);
    }

    // Only whoever runs the game sees the enemies' own page
    [Fact]
    public async Task APlayer_HasNoEnemiesPage_InTheirMenus()
    {
        var party = await OpenPartyAsync();

        await party.OpenMenuAsync("World");

        await Expect(party.MainNav.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "Bestiary" })).ToBeVisibleAsync();
        await Expect(party.MainNav.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "Enemies" })).ToHaveCountAsync(0);
    }
}

/// <summary>
/// The fight going on, as whoever runs the game sees it (anyone, with sign-in off): each enemy's HP, and the enemies'
/// own page.
/// </summary>
public class RunningAFightTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    [Fact]
    public async Task ThePlayPanel_ShowsTheEnemiesHP()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.PlayAsAsync(GameSeed.Druid.Name);

        await Expect(play.Fight.HealthBars).ToHaveCountAsync(GameSeed.LiveEnemies.Count);
        await Expect(play.Fight.Conditions).ToHaveCountAsync(0);
    }

    // As the bot decides for its commands (EncounterService.FightFor): with only one fight going, it's everyone's,
    // even those the DM didn't pick for it
    [Fact]
    public async Task WithOnlyOneFightGoing_SomeoneNotPicked_IsInItToo()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.PlayAsAsync(GameSeed.Barbarian.Name);

        await Expect(play.Fight.Name).ToHaveTextAsync(GameSeed.LiveFight);
    }

    [Fact]
    public async Task TheEnemiesPage_ListsWhoTheyreFighting_AndTheSavedMonsters()
    {
        await Page.GotoAsync("enemies");

        foreach (var enemy in GameSeed.LiveEnemies)
            await Expect(Page.Locator(".ld-title", new() { HasText = enemy })).ToBeVisibleAsync();
        await Expect(Page.Locator("main")).ToContainTextAsync(GameSeed.LiveFight);
        await Expect(Page.Locator(".ld-title", new() { HasText = GameSeed.Monster }).First).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task TheBestiary_ShowsTheMonstersFought()
    {
        var response = await Page.GotoAsync("bestiary");

        Assert.True(response?.Ok);
        await Expect(Page.Locator("main")).ToContainTextAsync("Bandit");
        Assert.Empty(ScriptErrors);
    }
}
