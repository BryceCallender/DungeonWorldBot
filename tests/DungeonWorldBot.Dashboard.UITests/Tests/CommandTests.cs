using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Bridge;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// Running the bot's commands from the dashboard: the dialog asks the bot, waits for it, and shows what it said.
/// </summary>
public class CommandTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    private const string Shapeshift = "shapeshift into";

    [Fact]
    public async Task Run_AsksTheBotAsTheViewer_AndShowsWhatItSaid()
    {
        var actions = await OpenActionsAsync();

        var dialog = await actions.OpenCommandAsync(Shapeshift);
        await dialog.FillAsync("form", GameSeed.DruidForm);
        await dialog.RunAsync();

        await Expect(dialog.ReplyTitles).ToHaveTextAsync(StandInBot.TitleFor(Shapeshift));
        var asked = await RanAsync(Shapeshift);
        Assert.Equal(GameSeed.Druid.ID, asked.UserID);
        Assert.Equal(GameSeed.DruidForm, asked.Options["form"]);
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task Run_WithoutWhatItNeeds_SaysSo_AndAsksTheBotNothing()
    {
        var actions = await OpenActionsAsync();

        var dialog = await actions.OpenCommandAsync(Shapeshift);
        await dialog.RunAsync();

        await Expect(dialog.Error).ToBeVisibleAsync();
        await Expect(dialog.Error).ToContainTextAsync("Fill in");
        // Suggestions for the form may be asked for as it opens, but nothing is run
        Assert.DoesNotContain(Bot.Seen, r => r.Command == Shapeshift && r.Kind == CommandRequestKind.Run);
    }

    [Fact]
    public async Task Run_ShowsWhyTheBotCouldNotRunIt()
    {
        Bot.Fail(Shapeshift, "Fern doesn't know that form.");
        var actions = await OpenActionsAsync();

        var dialog = await actions.OpenCommandAsync(Shapeshift);
        await dialog.FillAsync("form", "Bear");
        await dialog.RunAsync();

        await Expect(dialog.Error).ToHaveTextAsync("Fern doesn't know that form.");
        await Expect(dialog.ReplyTitles).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Typing_ShowsWhatTheBotSuggests_AndPickingOneFillsItIn()
    {
        Bot.Suggest("form", new CatalogChoice("Wolf (fast and fierce)", GameSeed.DruidForm));
        var actions = await OpenActionsAsync();

        var dialog = await actions.OpenCommandAsync(Shapeshift);
        await dialog.TypeAsync("form", "W");
        await Expect(dialog.Suggestions("form")).ToHaveTextAsync("Wolf (fast and fierce)");
        await dialog.PickSuggestionAsync("form", "Wolf");

        await Expect(dialog.Field("form")).ToHaveValueAsync(GameSeed.DruidForm);
    }

    [Fact]
    public async Task Closing_AndOpeningAnother_ClearsTheLastAnswer()
    {
        var actions = await OpenActionsAsync();
        var dialog = await actions.OpenCommandAsync(Shapeshift);
        await dialog.FillAsync("form", GameSeed.DruidForm);
        await dialog.RunAsync();
        await Expect(dialog.ReplyTitles).ToHaveCountAsync(1);

        await dialog.CloseAsync();
        await actions.OpenCommandAsync(Shapeshift);

        await Expect(dialog.ReplyTitles).ToHaveCountAsync(0);
        await Expect(dialog.Field("form")).ToHaveValueAsync(string.Empty);
    }
}
