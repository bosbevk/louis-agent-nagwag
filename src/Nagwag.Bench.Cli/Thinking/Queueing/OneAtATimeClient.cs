using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking.Queueing;

/// <summary>
/// The client of a model on this computer, which is asked one thing at a time, in the order the questions came. Two at
/// once share one graphics card, so the first photo of somebody would be told of much later.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="line">The one place at the server, shared by every client of it. Whoever made it lets it go.</param>
internal sealed class OneAtATimeClient(IChatClient inner, SemaphoreSlim line) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        await line.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            line.Release();
        }
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await line.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var updates = base.GetStreamingResponseAsync(messages, options, cancellationToken);
            await foreach (var update in updates.ConfigureAwait(false)) yield return update;
        }
        finally
        {
            line.Release();
        }
    }
}
