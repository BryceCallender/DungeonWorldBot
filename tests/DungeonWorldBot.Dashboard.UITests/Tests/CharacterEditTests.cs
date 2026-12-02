using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// A player editing their own sheet: armor, damage, alignment and race, but not stats or level, and nobody else's.
/// </summary>
public class CharacterEditTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task EditingTheirArmor_ChangesItOnTheSheet()
    {
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Druid.Name));

        await sheet.EditAsync(new Dictionary<string, string> { ["armor-magical"] = "2", ["alignment"] = "ChaoticGood", ["race"] = "Elves" });

        await Expect(sheet.Vital("Magic armor")).ToHaveTextAsync("2");
        await Expect(sheet.Summary).ToContainTextAsync("Elves · Chaotic Good");
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task TheirEditor_HasNoStatsOrLevel()
    {
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Druid.Name));

        await sheet.EditButton.ClickAsync();

        await Expect(sheet.Editor.Locator("[name=armor-physical]")).ToBeVisibleAsync();
        await Expect(sheet.Editor.Locator("[name=stat-str]")).ToHaveCountAsync(0);
        await Expect(sheet.Editor.Locator("[name=level]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task BadDamageDice_AreSentBack_InTheEditor()
    {
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Druid.Name));

        await sheet.EditAsync(new Dictionary<string, string> { ["damageDice"] = "lots" });

        await Expect(sheet.Editor).ToBeVisibleAsync();
        await Expect(sheet.FormError).ToContainTextAsync("isn't a dice roll");
    }

    [Fact]
    public async Task SomeoneElsesSheet_CantBeEdited()
    {
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Fighter.Name));

        await Expect(sheet.EditButton).ToHaveCountAsync(0);
        await Expect(sheet.Editor).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task PostingToSomeoneElsesSheet_IsForbidden()
    {
        // Their own sheet's form, sent at someone else's: a real token, so it's the permission that refuses it
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Druid.Name));
        var token = await sheet.Editor.Locator("[name=__RequestVerificationToken]").InputValueAsync();

        var response = await Page.APIRequest.PostAsync($"api/characters/{GameSeed.Fighter.ID}/sheet",
            new() { Form = Page.APIRequest.CreateFormData().Set("__RequestVerificationToken", token).Set("armor-physical", "9") });

        Assert.Equal(403, response.Status);
    }
}

/// <summary>
/// Whoever runs the game (anyone, with sign-in off) editing a sheet, stats and level included.
/// </summary>
public class GameMasterCharacterEditTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    [Fact]
    public async Task EditingStatsAndLevel_ChangesThemOnTheSheet()
    {
        var sheet = await OpenAsync(p => new CharacterPage(p, GameSeed.Fighter.Name));

        await sheet.EditAsync(new Dictionary<string, string> { ["stat-str"] = "16", ["level"] = "3", ["armor-physical"] = "3" });

        await Expect(sheet.StatValue("STR")).ToHaveTextAsync("16");
        await Expect(sheet.Summary).ToContainTextAsync("Level 3");
        await Expect(sheet.Vital("Armor")).ToHaveTextAsync("3");
        Assert.Empty(ScriptErrors);
    }
}
