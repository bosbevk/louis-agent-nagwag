using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Bench.Cli.Thinking.Queueing;

/// <summary>
/// The client of a model on this computer, which is asked one thing at a time: a movement's first look before all else,
/// and the others as they came. Two at once share one graphics card, so somebody new would be told of much later.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="line">The one place at the server, shared by every client of it.</param>
internal sealed class OneAtATimeClient(IChatClient inner, QuestionLine line) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        await line.EnterAsync(FirstInLine.Look, cancellationToken).ConfigureAwait(false);
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            line.Leave();
        }
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await line.EnterAsync(FirstInLine.Look, cancellationToken).ConfigureAwait(false);
        try
        {
            var updates = base.GetStreamingResponseAsync(messages, options, cancellationToken);
            await foreach (var update in updates.ConfigureAwait(false)) yield return update;
        }
        finally
        {
            line.Leave();
        }
    }
}
