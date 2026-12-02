using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using DungeonWorldBot.Dashboard.UITests.Pages;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The party's NPCs, and changing them, which writes to the game. With sign-in off anyone can, as whoever runs the game.
/// </summary>
public class NpcTests(OpenDashboard fixture) : OpenDashboardTest(fixture)
{
    // Each test's own, so what one adds never trips another
    private static string NewName() => $"Hob {Guid.NewGuid().ToString("N")[..6]}";

    [Fact]
    public async Task ListsTheNpcs_WithWhoTheyFollow()
    {
        var npcs = await OpenAsync(p => new NpcsPage(p));

        await Expect(npcs.List.Item(GameSeed.Hireling)).ToContainTextAsync($"follows {GameSeed.Druid.Name}");
        await Expect(npcs.List.Item(GameSeed.Witch)).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task PickingOne_ShowsThemInFull()
    {
        var npcs = await OpenAsync(p => new NpcsPage(p));

        await npcs.List.OpenAsync(GameSeed.Witch);

        await Expect(npcs.List.Shown).ToContainTextAsync(GameSeed.Witch);
        await Expect(npcs.List.Shown).ToContainTextAsync("Witch of the fen");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"npcs#npc-\d+$"));
    }

    [Fact]
    public async Task Adding_PutsThemWithTheParty()
    {
        var name = NewName();
        var npcs = await OpenAsync(p => new NpcsPage(p));

        await npcs.AddAsync(name, "Torchbearer", 4);

        await Expect(npcs.List.Item(name)).ToContainTextAsync("Torchbearer");
    }

    [Fact]
    public async Task Editing_ChangesThem()
    {
        var name = NewName();
        var renamed = NewName();
        var npcs = await OpenAsync(p => new NpcsPage(p));
        await npcs.AddAsync(name, "Porter", 4);

        await npcs.RenameAsync(name, renamed);

        await Expect(npcs.List.Item(renamed)).ToBeVisibleAsync();
        await Expect(npcs.List.Item(name)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task SendingAway_TakesThemOffTheList()
    {
        var name = NewName();
        var npcs = await OpenAsync(p => new NpcsPage(p));
        await npcs.AddAsync(name, "Porter", 4);

        await npcs.SendAwayAsync(name);

        await Expect(npcs.List.Item(name)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task AMistake_IsSaidInTheDialog_AndChangesNothing()
    {
        var npcs = await OpenAsync(p => new NpcsPage(p));
        var before = await npcs.List.Items.CountAsync();

        // No name: the browser's own check is skipped, as a stale page's would be, so the dashboard's is what stops it
        await npcs.NewButton.ClickAsync();
        await Page.Locator("dialog#npc-new form").EvaluateAsync("form => form.noValidate = true");
        await Page.Locator("dialog#npc-new [name=maxHp]").FillAsync("4");
        await Page.Locator("dialog#npc-new .modal-actions button.create").ClickAsync();

        await Expect(Page.Locator("dialog#npc-new .form-error, .desk-error").First).ToBeVisibleAsync();
        await Expect(npcs.List.Items).ToHaveCountAsync(before);
    }
}

/// <summary>
/// A player can see the NPCs but not change them.
/// </summary>
public class NpcPlayerTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    [Fact]
    public async Task APlayer_CantAddOrEditNpcs()
    {
        var npcs = await OpenAsync(p => new NpcsPage(p));

        await Expect(npcs.List.Item(GameSeed.Hireling)).ToBeVisibleAsync();
        await Expect(npcs.NewButton).ToHaveCountAsync(0);
        await npcs.List.OpenAsync(GameSeed.Hireling);
        await Expect(npcs.Card(GameSeed.Hireling).GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Edit" })).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task APlayersPost_ChangesNothing()
    {
        await OpenPartyAsync();
        // With the page's own antiforgery token, so it's the player check that stops it, not a missing token
        var token = await Page.Locator("input[name=__RequestVerificationToken]").First.InputValueAsync();

        var response = await Page.APIRequest.PostAsync("api/npcs", new()
        {
            Form = Page.APIRequest.CreateFormData().Set("__RequestVerificationToken", token).Set("name", "Sneaky").Set("maxHp", "4"),
        });

        // Forbidden, rather than the 400 a bad token would get
        Assert.Equal(403, response.Status);
        var npcs = await OpenAsync(p => new NpcsPage(p));
        await Expect(npcs.List.Item("Sneaky")).ToHaveCountAsync(0);
    }
}
