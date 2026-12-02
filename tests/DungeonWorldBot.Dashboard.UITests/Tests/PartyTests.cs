using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

public class PartyTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task Party_ShowsEveryCharacter_AndWhoIsSignedIn()
    {
        var party = await OpenPartyAsync();

        await Expect(party.Members).ToHaveCountAsync(GameSeed.Party.Count);
        await Expect(party.Member(GameSeed.Druid.Name)).ToBeVisibleAsync();
        await Expect(party.Member(GameSeed.Fighter.Name)).ToBeVisibleAsync();
        await Expect(party.SignedInAs).ToContainTextAsync(GameSeed.Druid.Name);
        await Expect(party.NeedsAttention).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task Character_OpensFromTheParty_AndLeadsBack()
    {
        var party = await OpenPartyAsync();

        var sheet = await party.OpenCharacterAsync(GameSeed.Fighter.Name);
        await Expect(Page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex($"^{sheet.Name}"));
        await Expect(sheet.Sections.First).ToBeVisibleAsync();

        party = await sheet.BackAsync();
        await Expect(party.Members).ToHaveCountAsync(GameSeed.Party.Count);
        Assert.Empty(ScriptErrors);
    }

    // Each page the top bar leads to opens, with nothing thrown by its scripts
    [Theory]
    [InlineData("")]
    [InlineData("actions")]
    [InlineData("sessions")]
    [InlineData("stats")]
    [InlineData("npcs")]
    [InlineData("bestiary")]
    [InlineData("rules")]
    [InlineData("moves")]
    [InlineData("spells")]
    [InlineData("classes")]
    [InlineData("scenes")]
    [InlineData("journey")]
    [InlineData("session/1")]
    [InlineData("character/900000000000000001/story")]
    [InlineData("character/900000000000000001/timeline")]
    public async Task Page_Opens_WithoutScriptErrors(string path)
    {
        var response = await Page.GotoAsync(path);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.True(response is { Ok: true }, $"/{path} answered {response?.Status}");
        await Expect(Page.Locator("main")).Not.ToBeEmptyAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task NotAPage_ShowsTheNotFoundPage()
    {
        var response = await Page.GotoAsync("no-such-page");

        Assert.Equal(404, response?.Status);
        await Expect(Page.Locator("main")).ToContainTextAsync("Not found", new() { IgnoreCase = true });
    }
}
