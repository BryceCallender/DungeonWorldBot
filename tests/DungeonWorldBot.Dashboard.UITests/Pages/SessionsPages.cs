using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// Every game night, newest first, the one going on now marked.
/// </summary>
public class SessionsPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "sessions";

    public ILocator Sessions => Page.Locator("ol.timeline > li");

    public ILocator Live => Page.Locator("ol.timeline > li.live");

    public ILocator Session(string title) => Sessions.Filter(new() { Has = Page.Locator("h2", new() { HasText = title }) });

    public async Task<SessionPage> OpenAsync(string title)
    {
        await Session(title).Locator("a.timeline-card").ClickAsync();
        var session = new SessionPage(Page, 0);
        await session.WaitUntilReadyAsync();
        return session;
    }
}

/// <summary>
/// One game night: its rolls, awards, what changed, and its fights.
/// </summary>
public class SessionPage(IPage page, int number) : DashboardPage(page)
{
    protected override string Path => $"session/{number}";

    public ILocator Title => Page.Locator(".session-head h1");

    public ILocator GoingOnNow => Page.Locator(".session-head").GetByText("Going on now");

    public ILocator Fights => Page.Locator("ul.session-fights > li");

    public ILocator Previous => Page.Locator(".session-pager a", new() { HasText = "‹" });

    public ILocator Next => Page.Locator(".session-pager a", new() { HasText = "›" });

    public async Task<FightPage> ReplayAsync(string fight)
    {
        await Fights.Filter(new() { HasText = fight }).GetByRole(AriaRole.Link, new() { Name = "Replay →" }).ClickAsync();
        var replay = new FightPage(Page, 0);
        await replay.WaitUntilReadyAsync();
        return replay;
    }
}

/// <summary>
/// A fight's replay: who fought, and everything that happened, blow by blow.
/// </summary>
public class FightPage(IPage page, int id) : DashboardPage(page)
{
    protected override string Path => $"fight/{id}";

    public ILocator Title => Page.Locator("main h1");

    public ILocator Back => Page.Locator("main a.back");
}
