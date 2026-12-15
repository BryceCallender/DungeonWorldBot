using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages;

/// <summary>
/// The scenes: encounter boards and maps, each a live canvas.
/// </summary>
public class ScenesPage(IPage page) : DashboardPage(page)
{
    protected override string Path => "scenes";

    /// <summary>
    /// Makes a map scene, which opens straight away.
    /// </summary>
    public async Task<ScenePage> CreateMapAsync(string name)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "+ New scene" }).ClickAsync();
        var dialog = Page.Locator("dialog#new-scene");
        await dialog.Locator("[name=name]").FillAsync(name);
        // The radio sits under its picture; the label is what's clicked
        await dialog.Locator("label.kind-option").Filter(new() { Has = Page.Locator("[value=Map]") }).ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Create" }).ClickAsync();
        await Page.WaitForURLAsync("**/scene/*");
        var scene = new ScenePage(Page, Page.Url.Split('/')[^1]);
        await scene.WaitUntilLiveAsync();
        return scene;
    }
}

/// <summary>
/// One scene's board (canvas.ts), drawn on and shared live with everyone who has it open.
/// </summary>
public class ScenePage(IPage page, string id) : DashboardPage(page)
{
    protected override string Path => $"scene/{id}";

    public string ID => id;

    public ILocator Status => Page.Locator("[data-status-text]");

    public ILocator FogButton => Page.Locator(".board-rail [data-tool=fog]");

    public ILocator Board => Page.Locator("#container");

    /// <summary>
    /// Once it's joined the scene, so what's saved is drawn and changes are sent.
    /// </summary>
    public Task WaitUntilLiveAsync() => Assertions.Expect(Status).ToHaveTextAsync("Live");

    /// <summary>
    /// Opens the same scene in another page, as someone else with it open would.
    /// </summary>
    public async Task<ScenePage> OpenAgainAsync(IPage other)
    {
        var scene = new ScenePage(other, id);
        await scene.GoToAsync();
        await scene.WaitUntilLiveAsync();
        return scene;
    }

    public async Task FogAllAsync()
    {
        await FogButton.ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Fog all" }).ClickAsync();
    }

    /// <summary>
    /// Brushes or drags out fog with the kind picked from the Fog strip (Hide, Reveal, Hide area, Reveal area), across
    /// the middle of the board.
    /// </summary>
    public async Task DrawFogAsync(string kind)
    {
        await FogButton.ClickAsync();
        await Page.Locator(".fog-picker").GetByRole(AriaRole.Button, new() { Name = kind, Exact = true }).ClickAsync();
        var box = (await Board.BoundingBoxAsync())!;
        var middle = new { X = box.X + box.Width / 2, Y = box.Y + box.Height / 2 };
        await Page.Mouse.MoveAsync(middle.X - 60, middle.Y - 40);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(middle.X + 60, middle.Y + 40, new() { Steps = 8 });
        await Page.Mouse.UpAsync();
    }

    /// <summary>
    /// How many pieces of fog (brushed, boxed or revealed) are on the board.
    /// </summary>
    public Task<int> FogCountAsync() =>
        Page.EvaluateAsync<int>("() => Konva.stages[0].getLayers().find(l => l.name() === 'fog').getChildren().length");

    /// <summary>
    /// How see-through the fog is drawn for whoever's looking: "1" is solid.
    /// </summary>
    public Task<string> FogOpacityAsync() =>
        Page.EvaluateAsync<string>("() => Konva.stages[0].getLayers().find(l => l.name() === 'fog').getNativeCanvasElement().style.opacity");

    /// <summary>
    /// Waits for the number of pieces of fog to come to <paramref name="count"/>, like after someone else changes it.
    /// </summary>
    public async Task WaitForFogAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (await FogCountAsync() != count && DateTime.UtcNow < deadline)
            await Task.Delay(50);
        Assert.Equal(count, await FogCountAsync());
    }

    /// <summary>
    /// Calls the canvas hub on a connection of its own, after joining this scene, past what the page's buttons let
    /// anyone do.
    /// </summary>
    /// <returns>The hub's error, or null if it took the call.</returns>
    public Task<string?> CallHubAsync(string method, params object[] args) =>
        Page.EvaluateAsync<string?>(HubCall, new { scene = id, method, args });

    // SignalR's JSON protocol by hand: each message ends with a record separator, and a completion (type 3) carries any
    // error. The bundled client isn't reachable from outside canvas.js.
    private const string HubCall = """
        async ({ scene, method, args }) => {
            const end = '\x1e';
            const { connectionToken } = await fetch('hubs/canvas/negotiate?negotiateVersion=1', { method: 'POST' }).then(r => r.json());
            const socket = new WebSocket(location.origin.replace('http', 'ws') + '/hubs/canvas?id=' + connectionToken);
            await new Promise(resolve => socket.onopen = resolve);
            const answers = {};
            const answered = new Promise(resolve => socket.onmessage = e => {
                for (const message of e.data.split(end).filter(Boolean).map(m => JSON.parse(m)))
                    if (message.type === 3) answers[message.invocationId] = message.error ?? null;
                if ('call' in answers) resolve();
            });
            socket.send(JSON.stringify({ protocol: 'json', version: 1 }) + end);
            socket.send(JSON.stringify({ type: 1, invocationId: 'join', target: 'Join', arguments: [scene] }) + end);
            socket.send(JSON.stringify({ type: 1, invocationId: 'call', target: method, arguments: args }) + end);
            await answered;
            socket.close();
            return answers.call;
        }
        """;
}
