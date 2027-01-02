using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView.Claims;

namespace Nagwag.Bench.Cli.Thinking.Failing;

/// <summary>
/// A model's client that ends an answer in the chat when nothing at all of it came in a minute. One that has begun to
/// come in is never ended, however long it takes.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for. It stands next to the provider's own
/// client, since a thought that is left out further on is a sign of life too.
/// </remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="clock">The time.</param>
internal sealed class SilentModelClient(IChatClient inner, TimeProvider clock) : DelegatingChatClient(inner)
{
    /// <summary>How long a person waits for the first sign of an answer.</summary>
    private static readonly TimeSpan LongestSilence = TimeSpan.FromSeconds(60);

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var silence = new CancellationTokenSource(
            ChatTurn.IsOfChat(options) ? LongestSilence : Timeout.InfiniteTimeSpan, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, silence.Token);
        await using var updates = base.GetStreamingResponseAsync(messages, options, either.Token)
            .GetAsyncEnumerator(either.Token);
        while (await HasMoreAsync(updates, silence, cancellationToken))
        {
            silence.CancelAfter(Timeout.InfiniteTimeSpan);
            yield return updates.Current;
        }
    }

    /// <summary>Whether another piece came. A yield can't sit in a try with a catch, so it is asked for here.</summary>
    private static async Task<bool> HasMoreAsync(IAsyncEnumerator<ChatResponseUpdate> updates,
        CancellationTokenSource silence, CancellationToken stop)
    {
        try
        {
            return await updates.MoveNextAsync();
        }
        // However the provider's client puts it, it was this that ended it, and not the person.
        catch (Exception) when (silence.IsCancellationRequested && !stop.IsCancellationRequested)
        {
            throw new TimeoutException();
        }
    }
}
