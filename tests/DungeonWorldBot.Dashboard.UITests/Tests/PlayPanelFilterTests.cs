using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages.Components;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The Play panel's filter box: typing narrows it to the commands that match, Enter opens the first, Escape clears it.
/// </summary>
public class PlayPanelFilterTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task Filtering_ShowsOnlyMatchingCommands_OpeningEverythingElseForThem()
    {
        var play = await OpenPlayAsync();
        // Something only under Everything else, so the filter has to open it to show the match
        var query = await TitleOf(play.EverythingElseCommands.First);

        await play.FilterAsync(query);

        await Expect(play.EverythingElse).ToHaveAttributeAsync("open", "");
        await Expect(play.ShownCommands.First).ToBeVisibleAsync();
        foreach (var command in await play.ShownCommands.AllAsync())
        {
            var said = $"{await command.TextContentAsync()} {await command.GetAttributeAsync("title")}";
            Assert.Contains(query, said, StringComparison.OrdinalIgnoreCase);
        }
        await Expect(play.Stats).ToBeHiddenAsync();
        await Expect(play.TwoD6).ToBeHiddenAsync();
        await Expect(play.NoMatches).ToBeHiddenAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task ClearingTheFilter_PutsThePanelBack()
    {
        var play = await OpenPlayAsync();
        var shownBefore = await play.ShownCommands.CountAsync();
        await play.FilterAsync(await TitleOf(play.EverythingElseCommands.First));

        await play.FilterAsync("");

        await Expect(play.ShownCommands).ToHaveCountAsync(shownBefore);
        await Expect(play.EverythingElse).Not.ToHaveAttributeAsync("open", "");
        await Expect(play.Stats).ToBeVisibleAsync();
        await Expect(play.TwoD6).ToBeVisibleAsync();
    }

    [Fact]
    public async Task NothingMatching_SaysSo()
    {
        var play = await OpenPlayAsync();

        await play.FilterAsync("no command is called this");

        await Expect(play.NoMatches).ToBeVisibleAsync();
        await Expect(play.ShownCommands).ToHaveCountAsync(0);
        await Expect(play.EverythingElse).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Enter_OpensTheFirstMatch()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();
        await play.FilterAsync(await TitleOf(play.RolledMoves.First));
        var first = await TitleOf(play.ShownCommands.First);

        await play.Filter.PressAsync("Enter");

        await party.CommandDialog.WaitUntilOpenAsync();
        await Expect(party.CommandDialog.Title).ToContainTextAsync(first);
    }

    [Fact]
    public async Task Escape_ClearsTheFilter_AndLeavesThePanelOpen()
    {
        var play = await OpenPlayAsync();
        await play.FilterAsync("no command is called this");

        await play.Filter.PressAsync("Escape");

        await Expect(play.Filter).ToHaveValueAsync("");
        await Expect(play.Root).ToBeVisibleAsync();
        await Expect(play.NoMatches).ToBeHiddenAsync();
        await Expect(play.Stats).ToBeVisibleAsync();
    }

    private async Task<PlayPanel> OpenPlayAsync() => await (await OpenPartyAsync()).OpenPlayAsync();

    private static async Task<string> TitleOf(ILocator command) =>
        (await command.Locator(".command-title").TextContentAsync())!.Trim();
}
