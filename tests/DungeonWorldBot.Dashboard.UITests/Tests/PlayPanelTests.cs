using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The Play button on every page, and what it opens: who they're playing, their moves and the dice.
/// </summary>
public class PlayPanelTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task Opens_WithWhoTheyrePlaying_AndTheirMoves()
    {
        var party = await OpenPartyAsync();

        var play = await party.OpenPlayAsync();

        await Expect(play.Playing).ToHaveTextAsync(GameSeed.Druid.Name);
        Assert.True(await play.Moves.CountAsync() > 0, "Expected the druid's moves");
        await Expect(play.TwoD6).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task RollingADie_RunsStraightAway_AndShowsWhatTheBotSaid()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.RollAsync("d20");

        await Expect(play.DiceResult.Locator(".reply-title")).ToHaveTextAsync(StandInBot.TitleFor("roll die"));
        var asked = await RanAsync("roll die");
        Assert.Equal(GameSeed.Druid.ID, asked.UserID);
        Assert.Contains("d20", asked.Options.Values);
        await Expect(party.CommandDialog.Root).ToBeHiddenAsync();
    }

    [Fact]
    public async Task AMove_OpensItsSheet_InTheCommandDialog()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.RolledMoves.First.ClickAsync();

        await party.CommandDialog.WaitUntilOpenAsync();
        await Expect(party.CommandDialog.RunButton).ToContainTextAsync("Roll");
    }
}
