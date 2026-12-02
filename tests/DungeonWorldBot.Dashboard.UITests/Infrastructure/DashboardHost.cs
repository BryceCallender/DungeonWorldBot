using DungeonWorldBot.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DungeonWorldBot.Dashboard.UITests.Infrastructure;

/// <summary>
/// The real dashboard on Kestrel, at a port of its own, over the databases in <paramref name="folder"/>: signed in as
/// <paramref name="signedInAs"/> (see DevSignIn), or with sign-in off, where anyone can act as anyone.
/// </summary>
/// <remarks>
/// Settings go in as environment variables: the dashboard reads them after its user secrets, so a developer's own
/// DatabasePath or Discord sign-in can never point the tests at a real database or a real sign-in.
/// </remarks>
public sealed class DashboardHost(string folder, SeededCharacter? signedInAs) : WebApplicationFactory<global::Program>
{
    public string GamePath { get; } = Path.Combine(folder, "SanaSolem.uitests.db");

    private string CanvasPath => Path.Combine(folder, "canvases.uitests.db");

    private Dictionary<string, string?> Settings => new()
    {
        ["DatabasePath"] = GamePath,
        ["CanvasDatabasePath"] = CanvasPath,
        ["Discord__SignIn"] = "false",
        // Empty rather than left out, so it's off even if a developer's own settings sign them in
        ["DevSignInAs"] = signedInAs?.ID.ToString() ?? string.Empty,
        ["DevSignInName"] = signedInAs?.Name ?? string.Empty,
        ["DungeonMasterId"] = GameSeed.DungeonMasterID.ToString(),
    };

    /// <summary>
    /// Starts it, and says where it's listening.
    /// </summary>
    public Uri Start()
    {
        foreach (var (name, value) in Settings)
            Environment.SetEnvironmentVariable(name, value);

        UseKestrel(0);
        StartServer();
        EnsureOnTestDatabase();

        var address = Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new Uri(address.EndsWith('/') ? address : address + "/");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment(Environments.Development);

    // Never run against anything but the database made for the tests
    private void EnsureOnTestDatabase()
    {
        using var scope = Services.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<DungeonWorldContext>().Database.GetConnectionString() ?? string.Empty;
        if (!connection.Contains(GamePath, StringComparison.Ordinal))
            throw new InvalidOperationException($"The dashboard isn't on the test database ({connection}). Stopping before it changes anything.");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var name in Settings.Keys)
            Environment.SetEnvironmentVariable(name, null);
    }
}
