using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using DungeonWorldBot.Data.Entities;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// Pages keep up with the game as the bot changes it, without a reload.
/// </summary>
public class LiveUpdateTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    [Fact]
    public async Task TheLiveDot_LightsOnceConnected()
    {
        var party = await OpenPartyAsync();

        await Expect(party.LiveDot).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\boff\b"));
    }

    // As when the DM adds one in Discord while the page is open
    [Fact]
    public async Task AnNpcAddedByTheBot_ShowsUpWithoutAReload()
    {
        var npcs = await OpenAsync(p => new NpcsPage(p));
        await Expect(new PartyPage(Page).LiveDot).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\boff\b"));
        var name = $"Newcomer {Guid.NewGuid().ToString("N")[..6]}";

        await using (var game = GameSeed.Context(Fixture.GamePath))
        {
            game.Npcs.Add(new Npc { Name = name, Role = "Wanderer", CurrentHP = 5, MaxHP = 5 });
            await game.SaveChangesAsync();
        }

        await Expect(npcs.List.Item(name)).ToBeVisibleAsync(new() { Timeout = 15_000 });
    }
}
