using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// Do anything (⌘K on a Mac, Ctrl+K elsewhere): finding a command, a character or a page by typing.
/// </summary>
public class PaletteTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task FindsACommand_AndOpensIt()
    {
        var party = await OpenPartyAsync();
        var palette = await party.OpenPaletteAsync();

        await palette.SearchAsync("shapeshift");
        await palette.ChooseFirstAsync();

        await party.CommandDialog.WaitUntilOpenAsync();
        await Expect(party.CommandDialog.Field("form")).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task FindsACharacter_AndGoesToTheirSheet()
    {
        var party = await OpenPartyAsync();
        var palette = await party.OpenPaletteAsync();

        await palette.SearchAsync(GameSeed.Fighter.Name);
        await palette.ChooseAsync(GameSeed.Fighter.Name);

        var sheet = new CharacterPage(Page, GameSeed.Fighter.Name);
        await sheet.WaitUntilReadyAsync();
        await Expect(Page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex($"^{GameSeed.Fighter.Name}"));
    }

    [Fact]
    public async Task Escape_ClosesIt()
    {
        var party = await OpenPartyAsync();
        var palette = await party.OpenPaletteAsync();

        await palette.CloseAsync();
    }
}
