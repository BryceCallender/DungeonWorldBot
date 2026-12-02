using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The Play panel with sign-in off, playing as each class in turn: their mechanic's commands are there to tap, like a
/// Paladin's /quest, and no one else's are.
/// </summary>
public class ClassPlayPanelTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    public static TheoryData<string> WithCommands => [.. GameSeed.WithCommands.Select(c => c.Name)];

    [Theory]
    [MemberData(nameof(WithCommands))]
    public async Task PlayingAs_OffersTheirMechanicsCommands_AndNoOneElses(string name)
    {
        var character = GameSeed.Party.Single(c => c.Name == name);
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.PlayAsAsync(name);

        Assert.True(await play.CommandsIn(character.CommandGroup!).CountAsync() > 0, $"Expected /{character.CommandGroup} for {character}");
        foreach (var other in GameSeed.WithCommands.Where(c => c.CommandGroup != character.CommandGroup))
            await Expect(play.CommandsIn(other.CommandGroup!)).ToHaveCountAsync(0);
        Assert.True(await play.RolledMoves.CountAsync() > 0, $"Expected moves to roll for {character}");
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task PlayingAsSomeoneWithNoMechanics_OffersNoneOfTheirCommands()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.PlayAsAsync(GameSeed.Fighter.Name);

        foreach (var mechanic in GameSeed.WithCommands)
            await Expect(play.CommandsIn(mechanic.CommandGroup!)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task PlayingAsTheDM_OffersTheDMsCommands_InPlaceOfACharacter()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();

        await play.PlayAsAsync("The DM");

        await Expect(play.Panel).ToContainTextAsync("Your DM commands");
        Assert.True(await play.DMCommands.CountAsync() > 0, "Expected the DM's commands");
    }

    // Who's picked is remembered in this browser, so the panel opens as them next time
    [Fact]
    public async Task WhoTheyPlayAs_IsRemembered_AfterAReload()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();
        await play.PlayAsAsync(GameSeed.Barbarian.Name);

        await Page.ReloadAsync();
        await party.WaitUntilReadyAsync();
        play = await party.OpenPlayAsync();

        await Expect(play.Playing).ToHaveTextAsync(GameSeed.Barbarian.Name);
    }

    // A Barbarian's move, opened from their panel, asks which appetite they're pursuing
    [Fact]
    public async Task ABarbariansMove_AsksWhatTheyrePursuing()
    {
        var party = await OpenPartyAsync();
        var play = await party.OpenPlayAsync();
        await play.PlayAsAsync(GameSeed.Barbarian.Name);

        await play.RolledMoves.First.ClickAsync();

        await party.CommandDialog.WaitUntilOpenAsync();
        await Expect(party.CommandDialog.Field("pursuing")).ToBeAttachedAsync();
    }
}
