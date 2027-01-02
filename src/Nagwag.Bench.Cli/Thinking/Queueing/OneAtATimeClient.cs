using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Bench.Cli.Thinking.Queueing;

/// <summary>
/// The client of a model on this computer, which is asked no more at once than its line has places: a movement's first
/// look before all else, and the others as they came. The time of a reading stands still while it waits here.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="line">The places at the server, shared by every client that asks for the same agent.</param>
internal sealed class OneAtATimeClient(IChatClient inner, QuestionLine line) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        await EnterAsync(cancellationToken).ConfigureAwait(false);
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
        await EnterAsync(cancellationToken).ConfigureAwait(false);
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

    /// <summary>Waits for a place, which takes nothing off the time of a reading.</summary>
    private async Task EnterAsync(CancellationToken stop)
    {
        var time = ReadingTime.Now;
        time?.Pause();
        await line.EnterAsync(FirstInLine.Look, stop).ConfigureAwait(false);
        time?.Resume();
    }
}
