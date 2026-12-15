using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// Fog of war on a scene, as whoever runs the game (anyone, with sign-in off): drawn over the board, saved with it,
/// sent live to everyone else with it open, and see-through for them so they can still read the map.
/// </summary>
public class FogTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    [Fact]
    public async Task FoggingTheBoard_ShowsLiveToOthers_AndIsStillThereAfterAReload()
    {
        var scenes = await OpenAsync(p => new ScenesPage(p));
        var scene = await scenes.CreateMapAsync("Fogged ford");
        var other = await scene.OpenAgainAsync(await Page.Context.NewPageAsync());

        await scene.FogAllAsync();
        await scene.WaitForFogAsync(1);

        await other.WaitForFogAsync(1);
        await scene.GoToAsync();
        await scene.WaitUntilLiveAsync();
        await scene.WaitForFogAsync(1);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task RevealingSomeFog_AddsAHoleInIt_ForEveryone()
    {
        var scenes = await OpenAsync(p => new ScenesPage(p));
        var scene = await scenes.CreateMapAsync("Misty ruins");
        var other = await scene.OpenAgainAsync(await Page.Context.NewPageAsync());

        await scene.FogAllAsync();
        await scene.DrawFogAsync("Reveal");
        await scene.DrawFogAsync("Hide area");

        await scene.WaitForFogAsync(3);
        await other.WaitForFogAsync(3);
    }

    [Fact]
    public async Task TheFog_IsSeeThrough_ForWhoeverRunsTheGame()
    {
        var scenes = await OpenAsync(p => new ScenesPage(p));
        var scene = await scenes.CreateMapAsync("Foggy moor");

        await scene.FogAllAsync();

        await Expect(scene.FogButton).ToBeVisibleAsync();
        Assert.NotEqual("1", await scene.FogOpacityAsync());
    }
}

/// <summary>
/// Fog of war as a player sees it: solid, with no way to change it, from the board or past it.
/// </summary>
public class FogAsAPlayerTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task APlayer_HasNoFogTool_AndSeesTheFogSolid()
    {
        var scenes = await OpenAsync(p => new ScenesPage(p));
        var scene = await scenes.CreateMapAsync("Player's sketch");

        await Expect(scene.FogButton).ToHaveCountAsync(0);
        Assert.Equal("1", await scene.FogOpacityAsync());
    }

    [Fact]
    public async Task TheHub_RefusesAPlayersFog()
    {
        var scenes = await OpenAsync(p => new ScenesPage(p));
        var scene = await scenes.CreateMapAsync("Player's peek");

        var error = await scene.CallHubAsync("AddItem", "peek", "fog", new { className = "Rect", attrs = new { } });

        Assert.Contains("Only the DM can change the fog.", error);
    }
}
