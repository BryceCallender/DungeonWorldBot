using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;
using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Infrastructure;

/// <summary>
/// What a set of browser tests shares, made once: a seeded game, the dashboard over it, the stand-in bot, and a browser.
/// Each test gets its own browser context (see <see cref="DashboardTest"/>), so cookies and storage don't carry over.
/// </summary>
/// <param name="signedInAs">Who every visit is signed in as, or null for sign-in off.</param>
/// <remarks>
/// HEADED=1 shows the browser, and SLOWMO=250 slows each step down by that many milliseconds, for watching a test run.
/// </remarks>
[SuppressMessage("Reliability", "CA1001", Justification = "xunit disposes it through IAsyncLifetime")]
public abstract class DashboardFixture(SeededCharacter? signedInAs) : IAsyncLifetime
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dashboard-uitests-" + Guid.NewGuid().ToString("N"));
    private DashboardHost? _host;
    private IPlaywright? _playwright;

    public Uri BaseUrl { get; private set; } = null!;

    /// <summary>
    /// The game's database, for a test to change behind the dashboard's back, as the bot does.
    /// </summary>
    public string GamePath => _host?.GamePath ?? throw new InvalidOperationException("Not started yet.");

    public StandInBot Bot { get; private set; } = null!;

    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_folder);
        _host = new DashboardHost(_folder, signedInAs);
        await GameSeed.CreateAsync(_host.GamePath);

        BaseUrl = _host.Start();
        await WarmUpAsync();
        Bot = new StandInBot(_host.GamePath);
        Bot.Start();

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
            SlowMo = float.TryParse(Environment.GetEnvironmentVariable("SLOWMO"), out var slowMo) ? slowMo : null,
        });
    }

    // The first page a fresh dashboard draws takes a while (everything's compiled as it's first used), longer than a
    // test waits, so a few are asked for before any test runs
    private async Task WarmUpAsync()
    {
        using var client = new HttpClient { BaseAddress = BaseUrl, Timeout = TimeSpan.FromMinutes(1) };
        foreach (var path in new[] { "", "actions", "api/commands/" })
            using (await client.GetAsync(path)) { }
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
            await Browser.DisposeAsync();
        _playwright?.Dispose();
        if (Bot is not null)
            await Bot.DisposeAsync();
        if (_host is not null)
            await _host.DisposeAsync();

        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Left for the OS to clear from the temp folder
        }
    }
}

/// <summary>
/// The dashboard as a player sees it: signed in as the druid.
/// </summary>
public sealed class PlayerDashboard() : DashboardFixture(GameSeed.Druid);

/// <summary>
/// The dashboard with sign-in off, as when trying it locally: anyone can act as any character, or as the DM, picked in
/// "Act as" and "Play as".
/// </summary>
public sealed class OpenDashboard() : DashboardFixture(signedInAs: null);

/// <summary>
/// The tests on <see cref="PlayerDashboard"/>, sharing it.
/// </summary>
[CollectionDefinition(Name)]
public class OnPlayerDashboard : ICollectionFixture<PlayerDashboard>
{
    public const string Name = "Player dashboard";
}

/// <summary>
/// The tests on <see cref="OpenDashboard"/>, sharing it.
/// </summary>
[CollectionDefinition(Name)]
public class OnOpenDashboard : ICollectionFixture<OpenDashboard>
{
    public const string Name = "Open dashboard";
}
