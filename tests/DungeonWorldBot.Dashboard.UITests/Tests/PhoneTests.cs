using DungeonWorldBot.Dashboard.UITests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace DungeonWorldBot.Dashboard.UITests.Tests;

/// <summary>
/// The dashboard on a phone: the tab bar along the bottom takes over from the top bar's links.
/// </summary>
public class PhoneTests(PlayerDashboard fixture) : PlayerTest(fixture)
{
    private async Task<Pages.PartyPage> OpenOnAPhoneAsync()
    {
        await Page.SetViewportSizeAsync(390, 844);
        return await OpenPartyAsync();
    }

    [Fact]
    public async Task TheTabBar_StandsInForTheTopBar()
    {
        var party = await OpenOnAPhoneAsync();

        await Expect(party.PhoneNav.TabBar).ToBeVisibleAsync();
        await Expect(party.MainNav).ToBeHiddenAsync();
        foreach (var tab in new[] { "Party", "Scenes", "Sessions" })
            await Expect(party.PhoneNav.Tab(tab)).ToBeVisibleAsync();
        Assert.Empty(ScriptErrors);
    }

    [Fact]
    public async Task More_ListsTheRest_AndLeadsThere()
    {
        var party = await OpenOnAPhoneAsync();

        await party.PhoneNav.OpenMoreAsync();
        await Expect(party.PhoneNav.MoreLink("All commands")).ToBeVisibleAsync();
        await party.PhoneNav.MoreLink("Rulebook").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/rules$"));
    }

    [Fact]
    public async Task ThePlayTab_OpensThePlayPanel()
    {
        var party = await OpenOnAPhoneAsync();

        await party.PhoneNav.PlayTab.ClickAsync();

        await party.PlayPanel.WaitUntilLoadedAsync();
        await Expect(party.PlayPanel.Playing).ToHaveTextAsync(GameSeed.Druid.Name);
    }

    [Fact]
    public async Task ThePageNeverScrollsSideways()
    {
        await OpenOnAPhoneAsync();

        foreach (var path in new[] { "", "actions", "sessions", "npcs", "rules", $"character/{GameSeed.Druid.ID}" })
        {
            await Page.GotoAsync(path);
            var overflow = await Page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
            if (overflow > 0)
                Assert.Fail($"/{path} is {overflow}px wider than the phone. Past its edge:\n{await TooWideAsync()}");
        }
    }

    // What reaches past the phone's right edge, to say which part of the page to fix. Some of it may be meant to, like
    // links in a row that scrolls on its own.
    private Task<string> TooWideAsync() => Page.EvaluateAsync<string>("""
        () => {
            const width = document.documentElement.clientWidth;
            return [...document.querySelectorAll('body *')]
                .filter(e => e.getClientRects().length && e.getBoundingClientRect().right > width + 1)
                .slice(0, 20)
                .map(e => `${e.tagName.toLowerCase()}${e.id ? '#' + e.id : ''}.${[...e.classList].join('.')} reaches ${Math.round(e.getBoundingClientRect().right)}px`)
                .join('\n');
        }
        """);
}
