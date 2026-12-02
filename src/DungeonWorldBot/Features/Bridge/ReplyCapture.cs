using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Rest.Core;
using Remora.Results;

namespace DungeonWorldBot.Features.Bridge;

/// <summary>
/// Notes the messages the bot posts (or edits) while running a command for the dashboard, so the dashboard can show
/// what the command said. Commands post through <see cref="IDiscordRestChannelAPI"/> however they reply, which
/// <see cref="AddReplyCapture"/> wraps to see each one.
/// </summary>
/// <remarks>
/// The first message a run posts also gets a byline (see <see cref="Start"/>): game chat doesn't otherwise show who ran
/// it, as Discord does above a slash command typed there.
/// </remarks>
public static class ReplyCapture
{
    /// <summary>
    /// What one run has posted, and the byline for its first message.
    /// </summary>
    private record Run(List<IMessage> Seen, string Byline)
    {
        public bool BylineUsed { get; set; }

        /// <summary>
        /// The message the byline went on, kept on it when that message is edited, like a dramatic roll's reveal.
        /// </summary>
        public Snowflake? BylinedID { get; set; }
    }

    // Flows with the run's awaits, so only what that command posts is noted, whatever else the bot is doing at the time
    private static readonly AsyncLocal<Run?> Current = new();

    /// <summary>
    /// Starts noting what's posted, until <see cref="Stop"/>. Called from the run itself, so it flows into the command.
    /// </summary>
    /// <param name="byline">Put above the first message posted, like "-# Fern used /roll from the dashboard".</param>
    public static List<IMessage> Start(string byline) => (Current.Value = new Run([], byline)).Seen;

    public static void Stop() => Current.Value = null;

    /// <summary>
    /// A message's content without the byline put on it, for showing on the dashboard, which knows who ran it.
    /// </summary>
    public static string? WithoutByline(string byline, string? content) =>
        content is not null && content.StartsWith(byline, StringComparison.Ordinal)
            ? content[byline.Length..].TrimStart('\n')
            : content;

    private static string WithByline(string byline, string? content) =>
        string.IsNullOrEmpty(content) ? byline : $"{byline}\n{content}";

    /// <summary>
    /// Puts the byline on the content of the run's first message, or of that message's edits when they replace the
    /// content. Says whether this is the first message, so the message posted can be noted as the bylined one.
    /// </summary>
    private static bool AddByline(MethodInfo method, object?[] args)
    {
        if (Current.Value is not { } run)
            return false;

        var content = Array.FindIndex(method.GetParameters(), p => p.Name == "content");
        if (content < 0 || args[content] is not Optional<string> given)
            return false;

        var isFirst = method.Name == nameof(IDiscordRestChannelAPI.CreateMessageAsync) && !run.BylineUsed;
        var isBylinedEdit = method.Name == nameof(IDiscordRestChannelAPI.EditMessageAsync)
                            && args[1] is Snowflake edited && edited == run.BylinedID
                            && given.HasValue;
        if (!isFirst && !isBylinedEdit)
            return false;

        run.BylineUsed = true;
        args[content] = new Optional<string>(WithByline(run.Byline, given.OrDefault(null)));
        return isFirst;
    }

    private static void Saw(IMessage message, bool bylined)
    {
        if (Current.Value is not { } run)
            return;

        var seen = run.Seen;
        lock (seen)
        {
            if (bylined)
                run.BylinedID = message.ID;

            // An edit, like a dramatic roll's reveal, replaces what was first posted
            var index = seen.FindIndex(m => m.ID == message.ID);
            if (index >= 0)
                seen[index] = message;
            else
                seen.Add(message);
        }
    }

    /// <summary>
    /// Wraps whatever posts the bot's messages (Remora's API, behind its cache) to note them during a run.
    /// </summary>
    public static IServiceCollection AddReplyCapture(this IServiceCollection services)
    {
        var original = services.Last(d => d.ServiceType == typeof(IDiscordRestChannelAPI));
        services.Remove(original);
        services.Add(ServiceDescriptor.Describe(
            typeof(IDiscordRestChannelAPI),
            provider => CapturingChannelAPI.Wrap((IDiscordRestChannelAPI)Create(provider, original)),
            original.Lifetime));
        return services;
    }

    private static object Create(IServiceProvider provider, ServiceDescriptor descriptor) =>
        descriptor.ImplementationInstance
        ?? descriptor.ImplementationFactory?.Invoke(provider)
        ?? ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!);

    /// <summary>
    /// Passes every call through, bylining and noting the messages created or edited.
    /// </summary>
    public class CapturingChannelAPI : DispatchProxy
    {
        private IDiscordRestChannelAPI _inner = null!;

        public static IDiscordRestChannelAPI Wrap(IDiscordRestChannelAPI inner)
        {
            var proxy = Create<IDiscordRestChannelAPI, CapturingChannelAPI>();
            ((CapturingChannelAPI)(object)proxy)._inner = inner;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            var posts = targetMethod!.Name is nameof(IDiscordRestChannelAPI.CreateMessageAsync) or nameof(IDiscordRestChannelAPI.EditMessageAsync);
            var bylined = posts && args is not null && AddByline(targetMethod, args);

            object? result;
            try
            {
                result = targetMethod.Invoke(_inner, args);
            }
            catch (TargetInvocationException e) when (e.InnerException is not null)
            {
                ExceptionDispatchInfo.Throw(e.InnerException);
                throw;
            }

            return posts && result is Task<Result<IMessage>> sent
                ? NoteAsync(sent, bylined)
                : result;
        }

        private static async Task<Result<IMessage>> NoteAsync(Task<Result<IMessage>> sent, bool bylined)
        {
            var result = await sent;
            if (result.IsSuccess)
                Saw(result.Entity, bylined);
            return result;
        }
    }
}
