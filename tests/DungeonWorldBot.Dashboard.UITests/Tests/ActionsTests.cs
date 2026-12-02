using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The Actions page: every command the bot offers this player, grouped and filterable.
/// </summary>
public class ActionsTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task ListsTheBotsCommands_ByGroup()
    {
        var actions = await OpenActionsAsync();

        await Expect(actions.Groups.First).ToBeVisibleAsync();
        Assert.True(await actions.VisibleCommands.CountAsync() > 10, "Expected the bot's commands to be listed");
        Assert.Empty(ScriptErrors);
    }

    // A druid has Shapeshifting, so /shapeshift is theirs; only the DM sees the DM's commands
    [Fact]
    public async Task ShowsWhatTheirCharacterHas_ButNotTheDMs()
    {
        var actions = await OpenActionsAsync();

        await Expect(actions.Command("shapeshift into")).ToBeVisibleAsync();
        await Expect(Page.Locator(".action-list li[data-dm]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Filtering_LeavesOnlyWhatMatches()
    {
        var actions = await OpenActionsAsync();
        var all = await actions.VisibleCommands.CountAsync();

        await actions.FilterAsync("shapeshift");

        await Expect(actions.Command("shapeshift into")).ToBeVisibleAsync();
        var left = await actions.VisibleCommands.CountAsync();
        Assert.InRange(left, 1, all - 1);
    }
}
