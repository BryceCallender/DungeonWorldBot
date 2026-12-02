using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The game nights: tonight's on the home page, every one listed, each with its fights to replay.
/// </summary>
public class SessionTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task Home_ShowsTonightsGame_GoingOnNow()
    {
        var party = await OpenPartyAsync();

        await Expect(party.TonightTitle).ToHaveTextAsync(GameSeed.LiveSession);
        await Expect(party.Tonight).ToContainTextAsync("Going on now");
    }

    [Fact]
    public async Task Sessions_ListsEveryNight_TheOneGoingOnMarked()
    {
        var sessions = await OpenAsync(p => new SessionsPage(p));

        await Expect(sessions.Sessions).ToHaveCountAsync(3);
        await Expect(sessions.Live).ToHaveCountAsync(1);
        await Expect(sessions.Live).ToContainTextAsync(GameSeed.LiveSession);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task ANight_ShowsItsFights_AndPagesToTheNext()
    {
        var sessions = await OpenAsync(p => new SessionsPage(p));

        var night = await sessions.OpenAsync(GameSeed.FirstSession);

        await Expect(night.Title).ToContainTextAsync(GameSeed.FirstSession);
        await Expect(night.Fights).ToContainTextAsync([GameSeed.PastFight]);
        await Expect(night.Previous).ToHaveCountAsync(0);
        await night.Next.ClickAsync();
        await Expect(night.Title).ToContainTextAsync(GameSeed.SecondSession);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task TheNightGoingOn_SaysSo()
    {
        var sessions = await OpenAsync(p => new SessionsPage(p));

        var night = await sessions.OpenAsync(GameSeed.LiveSession);

        await Expect(night.GoingOnNow).ToBeVisibleAsync();
    }

    [Fact]
    public async Task AFight_ReplaysFromItsNight()
    {
        var sessions = await OpenAsync(p => new SessionsPage(p));
        var night = await sessions.OpenAsync(GameSeed.FirstSession);

        var fight = await night.ReplayAsync(GameSeed.PastFight);

        await Expect(fight.Title).ToContainTextAsync(GameSeed.PastFight);
        await Expect(Page.Locator("main")).ToContainTextAsync(GameSeed.Fighter.Name);
        await Expect(fight.Back).ToContainTextAsync(GameSeed.FirstSession);
        Assert.Empty(ScriptErrors);
    }
}
