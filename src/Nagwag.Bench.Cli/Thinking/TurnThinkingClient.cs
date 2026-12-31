using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model's client that lets a turn think as hard as its agent's own setting says, whatever the model's profile says.
/// Any other request goes on as it came.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). The framework gives each turn its profile's thinking and has no setting for one agent, so
/// the turn says it here, as it says whose turn it is.
/// </remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="usual">
/// How a turn thinks that says nothing itself, as the chat's; none leaves it to the model's profile.
/// </param>
internal sealed class TurnThinkingClient(IChatClient inner, LeastThinking? usual) : DelegatingChatClient(inner)
{
    private static readonly AsyncLocal<LeastThinking?> Now = new();

    /// <summary>
    /// From here on the caller's own requests think like this. .NET forgets it as the caller's async method ends.
    /// </summary>
    public static void ThinkAs(LeastThinking thinking) => Now.Value = thinking;

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        FindThinking(options) is not { } thinking
            ? base.GetResponseAsync(messages, options, cancellationToken)
            : thinking.AskAsync(effort => base.GetResponseAsync(messages, With(options!, effort), cancellationToken),
                IsTurnedDown);

    /// <inheritdoc />
    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        FindThinking(options) is not { } thinking
            ? base.GetStreamingResponseAsync(messages, options, cancellationToken)
            : StreamAsync(effort => base.GetStreamingResponseAsync(messages, With(options!, effort),
                cancellationToken), thinking, cancellationToken);

    /// <summary>
    /// How hard this request may think by its agent's own setting; none when nobody set one. A request with no tools is
    /// a picture's reading, which says that itself, and one that forces a tool takes no thinking at all.
    /// </summary>
    private LeastThinking? FindThinking(ChatOptions? options) =>
        options is { Tools.Count: > 0, ToolMode: not RequiredChatToolMode } ? Now.Value ?? usual : null;

    private static ChatOptions With(ChatOptions options, ReasoningEffort effort)
    {
        var copy = options.Clone();
        copy.Reasoning = new ReasoningOptions { Effort = effort, Output = ReasoningOutput.None };
        return copy;
    }

    /// <summary>Streams the answer. A model says that it takes no such request before its first piece.</summary>
    private static async IAsyncEnumerable<ChatResponseUpdate> StreamAsync(
        Func<ReasoningEffort, IAsyncEnumerable<ChatResponseUpdate>> ask, LeastThinking thinking,
        [EnumeratorCancellation] CancellationToken stop)
    {
        var (updates, hasMore) = await thinking.AskAsync(effort => OpenAsync(ask(effort), stop), IsTurnedDown);
        await using var open = updates;
        while (hasMore)
        {
            yield return updates.Current;
            hasMore = await updates.MoveNextAsync();
        }
    }

    /// <summary>An answer with its first piece in, if it has any.</summary>
    private static async Task<(IAsyncEnumerator<ChatResponseUpdate> Updates, bool HasMore)> OpenAsync(
        IAsyncEnumerable<ChatResponseUpdate> answer, CancellationToken stop)
    {
        var updates = answer.GetAsyncEnumerator(stop);
        try
        {
            return (updates, await updates.MoveNextAsync());
        }
        catch
        {
            await updates.DisposeAsync();
            throw;
        }
    }

    private static bool IsTurnedDown(Exception failure) => ModelRefusals.Of(failure) is ModelRefusal.BadRequest;
}
