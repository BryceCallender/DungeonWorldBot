using System.Text.RegularExpressions;
using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// Every class's sheet, each with its own moves, resources and cards, opens from the party without anything breaking.
/// </summary>
public class CharacterSheetTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    public static TheoryData<string> Party => [.. GameSeed.Party.Select(c => c.Name)];

    [Theory]
    [MemberData(nameof(Party))]
    public async Task Opens_ForEveryClass(string name)
    {
        var party = await OpenPartyAsync();

        var sheet = await party.OpenCharacterAsync(name);

        await Expect(Page).ToHaveTitleAsync(new Regex($"^{Regex.Escape(name)}"));
        await Expect(sheet.Sections.First).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }
}
