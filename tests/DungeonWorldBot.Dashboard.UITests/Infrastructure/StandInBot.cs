using System.Collections.Concurrent;
using System.Text.Json;
using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Bridge;
using Microsoft.EntityFrameworkCore;

namespace DungeonWorldBot.Dashboard.UITests.Infrastructure;

/// <summary>
/// A command the dashboard asked the bot for, as the stand-in saw it.
/// </summary>
public record SeenRequest(ulong UserID, CommandRequestKind Kind, string Command, IReadOnlyDictionary<string, string> Options);

/// <summary>
/// Answers what the dashboard asks of the bot (see <see cref="CommandRequest"/>) the way the bot's CommandRequestWorker
/// does, without Discord: each run is answered with an embed naming the command and what it was given, and each
/// suggestion from what a test set up. What the bot really does with a command is the bot's tests' business; these check
/// the dashboard asks for the right thing and shows the answer.
/// </summary>
public sealed class StandInBot(string gamePath) : IAsyncDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<SeenRequest> _seen = new();
    private readonly ConcurrentDictionary<string, IReadOnlyList<CatalogChoice>> _suggestions = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _errors = new(StringComparer.OrdinalIgnoreCase);
    private Task? _running;

    public IReadOnlyList<SeenRequest> Seen => [.. _seen];

    /// <summary>
    /// Whether it answers at all, as the bot doesn't while it's off.
    /// </summary>
    public bool Answering { get; set; } = true;

    public static string TitleFor(string command) => $"Ran /{command}";

    public void Start() => _running = Task.Run(() => LoopAsync(_stop.Token));

    /// <summary>
    /// What it suggests for an option of any command, like the forms for "form".
    /// </summary>
    public void Suggest(string option, params CatalogChoice[] choices) => _suggestions[option] = choices;

    /// <summary>
    /// Has a command fail with the reason given, as the bot does when a command can't be run.
    /// </summary>
    public void Fail(string command, string error) => _errors[command] = error;

    /// <summary>
    /// Forgets what each test set up and saw, so the next starts clean.
    /// </summary>
    public void Reset()
    {
        _seen.Clear();
        _suggestions.Clear();
        _errors.Clear();
        Answering = true;
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(ct))
        {
            if (!Answering)
                continue;

            try
            {
                await AnswerWaitingAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // The dashboard writing at the same moment: the next look will do
            }
        }
    }

    private async Task AnswerWaitingAsync(CancellationToken ct)
    {
        await using var context = GameSeed.Context(gamePath);
        var waiting = await context.CommandRequests.Where(r => r.ResolvedAt == null).OrderBy(r => r.ID).ToListAsync(ct);
        foreach (var request in waiting)
        {
            var options = JsonSerializer.Deserialize(request.Options, BridgeJson.Default.DictionaryStringString) ?? [];
            _seen.Enqueue(new SeenRequest(request.UserID.Value, request.Kind, request.Command, options));

            request.ResolvedAt = DateTimeOffset.UtcNow;
            if (_errors.TryGetValue(request.Command, out var error))
                request.Error = error;
            else
                request.Reply = JsonSerializer.Serialize(Answer(request, options), BridgeJson.Default.CommandReply);
        }

        await context.SaveChangesAsync(ct);
    }

    private CommandReply Answer(CommandRequest request, Dictionary<string, string> options)
    {
        if (request.Kind == CommandRequestKind.Suggest)
            return CommandReply.Suggested(_suggestions.GetValueOrDefault(request.Focused ?? string.Empty) ?? []);

        var fields = options.Select(o => new ReplyField(o.Key, o.Value)).ToList();
        return CommandReply.Posted([new ReplyMessage(null, [new ReplyEmbed(TitleFor(request.Command), "Done, as asked.", fields, null, 0x4A90D9)])]);
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        if (_running is not null)
        {
            try
            {
                await _running;
            }
            catch (OperationCanceledException)
            {
                // Stopped
            }
        }

        _stop.Dispose();
    }
}
