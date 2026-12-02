using DungeonWorldBot.Dashboard.UITests.Pages;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Infrastructure;

/// <summary>
/// A browser test: a fresh browser context and page on the shared dashboard, with the page's script errors noted so a
/// test can check none were thrown.
/// </summary>
/// <remarks>
/// TRACE=1 saves a Playwright trace of each test to test-results/, to open with `pwsh playwright.ps1 show-trace`.
/// </remarks>
public abstract class DashboardTest(DashboardFixture fixture) : IAsyncLifetime
{
    private static readonly bool Tracing = Environment.GetEnvironmentVariable("TRACE") == "1";

    private readonly List<string> _scriptErrors = [];
    private IBrowserContext _context = null!;

    protected DashboardFixture Fixture { get; } = fixture;

    protected IPage Page { get; private set; } = null!;

    protected StandInBot Bot => Fixture.Bot;

    /// <summary>
    /// Errors the page's scripts threw, or wrote to the console as errors.
    /// </summary>
    protected IReadOnlyList<string> ScriptErrors => _scriptErrors;

    public async Task InitializeAsync()
    {
        Bot.Reset();
        _context = await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = Fixture.BaseUrl.ToString(),
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
        });
        // Long enough for the bot's answer to be polled for, short enough to fail quickly
        _context.SetDefaultTimeout(10_000);
        Assertions.SetDefaultExpectTimeout(10_000);

        if (Tracing)
            await _context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true });

        Page = await _context.NewPageAsync();
        Page.PageError += (_, error) => _scriptErrors.Add(error);
        Page.Console += (_, message) =>
        {
            if (message.Type == "error")
                _scriptErrors.Add(message.Text);
        };
    }

    public async Task DisposeAsync()
    {
        if (Tracing)
            await _context.Tracing.StopAsync(new TracingStopOptions { Path = Path.Combine("test-results", $"{GetType().Name}-{Guid.NewGuid():N}.zip") });
        await _context.DisposeAsync();
    }

    /// <summary>
    /// Opens the party page, where every visit starts.
    /// </summary>
    protected async Task<PartyPage> OpenPartyAsync()
    {
        var party = new PartyPage(Page);
        await party.GoToAsync();
        return party;
    }

    /// <summary>
    /// Opens any page, made with its page object's constructor, e.g. <c>OpenAsync(p => new NpcsPage(p))</c>.
    /// </summary>
    protected async Task<TPage> OpenAsync<TPage>(Func<IPage, TPage> create) where TPage : DashboardPage
    {
        var page = create(Page);
        await page.GoToAsync();
        return page;
    }

    protected async Task<ActionsPage> OpenActionsAsync()
    {
        var actions = new ActionsPage(Page);
        await actions.GoToAsync();
        return actions;
    }

    /// <summary>
    /// Waits for the stand-in bot to have been asked to run <paramref name="command"/>, and says what it was given.
    /// </summary>
    protected async Task<SeenRequest> RanAsync(string command)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            if (Bot.Seen.LastOrDefault(r => r.Command == command && r.Kind == Data.Entities.CommandRequestKind.Run) is { } seen)
                return seen;
            await Task.Delay(50);
        }

        throw new Xunit.Sdk.XunitException($"The bot was never asked to run /{command}. It was asked: {string.Join(", ", Bot.Seen.Select(s => s.Command))}");
    }
}

/// <summary>
/// A test as a player sees the dashboard: signed in as the druid (see <see cref="PlayerDashboard"/>).
/// </summary>
[Collection(OnPlayerDashboard.Name)]
public abstract class PlayerTest(PlayerDashboard fixture) : DashboardTest(fixture);

/// <summary>
/// A test on the dashboard with sign-in off, acting as whichever character it picks (see <see cref="OpenDashboard"/>).
/// </summary>
[Collection(OnOpenDashboard.Name)]
public abstract class OpenDashboardTest(OpenDashboard fixture) : DashboardTest(fixture);
