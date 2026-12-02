using System.Text.RegularExpressions;
using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The Actions page with sign-in off, acting as each class in turn: only the commands for what their character has show,
/// like /jar for a Necromancer, and run as them.
/// </summary>
public partial class ClassActionsTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    public static TheoryData<string> WithCommands => [.. GameSeed.WithCommands.Select(c => c.Name)];

    [GeneratedRegex(@"\bnot-theirs\b")]
    private static partial Regex NotTheirs();

    [Theory]
    [MemberData(nameof(WithCommands))]
    public async Task ActingAs_ShowsTheirMechanicsCommands_AndNoOneElses(string name)
    {
        var character = GameSeed.Party.Single(c => c.Name == name);
        var actions = await OpenActionsAsync();

        await actions.ActAsAsync(name);

        await Expect(actions.TheirCommandsIn(character.CommandGroup!).First).ToBeVisibleAsync();
        foreach (var other in GameSeed.WithCommands.Where(c => c.CommandGroup != character.CommandGroup))
            await Expect(actions.Group(other.CommandGroup!)).ToHaveClassAsync(NotTheirs());
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task ActingAsSomeoneWithNoMechanics_HidesEveryMechanicsCommands()
    {
        var actions = await OpenActionsAsync();

        await actions.ActAsAsync(GameSeed.Fighter.Name);

        foreach (var mechanic in GameSeed.WithCommands)
            await Expect(actions.Group(mechanic.CommandGroup!)).ToHaveClassAsync(NotTheirs());
        await Expect(actions.TheirCommandsIn("move").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ActingAsTheDM_ShowsEverything_DMCommandsToo()
    {
        var actions = await OpenActionsAsync();

        await actions.ActAsAsync("The DM");

        await Expect(actions.NotTheirGroups).ToHaveCountAsync(0);
        await Expect(Page.Locator(".action-list > li[data-dm]:not(.not-theirs)").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SwitchingWhoActs_SwapsTheirCommands()
    {
        var actions = await OpenActionsAsync();
        var wizard = GameSeed.WithCommands.Single(c => c.CommandGroup == "spell");

        await actions.ActAsAsync(GameSeed.Druid.Name);
        await Expect(actions.Group("spell")).ToHaveClassAsync(NotTheirs());

        await actions.ActAsAsync(wizard.Name);
        await Expect(actions.Group("shapeshift")).ToHaveClassAsync(NotTheirs());
        await Expect(actions.TheirCommandsIn("spell").First).ToBeVisibleAsync();
    }

    // Appetites isn't a command of its own: each move asks which appetite they're pursuing, for a Barbarian only
    [Fact]
    public async Task AMove_AsksWhatABarbarianIsPursuing_AndNoOneElse()
    {
        var actions = await OpenActionsAsync();

        await actions.ActAsAsync(GameSeed.Barbarian.Name);
        var dialog = await actions.OpenCommandAsync("move hack-and-slash");
        // On a move sheet it's folded under More options
        await Expect(dialog.Field("pursuing")).ToBeAttachedAsync();
        await dialog.CloseAsync();

        await actions.ActAsAsync(GameSeed.Fighter.Name);
        await actions.OpenCommandAsync("move hack-and-slash");
        await Expect(dialog.Field("pursuing")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Running_GoesToTheBotAsWhoeverActs()
    {
        var necromancer = GameSeed.WithCommands.Single(c => c.CommandGroup == "jar");
        var actions = await OpenActionsAsync();

        await actions.ActAsAsync(necromancer.Name);
        var dialog = await actions.OpenCommandAsync("jar list");
        await dialog.RunAsync();

        await Expect(dialog.ReplyTitles).ToHaveTextAsync(StandInBot.TitleFor("jar list"));
        Assert.Equal(necromancer.ID, (await RanAsync("jar list")).UserID);
    }
}
