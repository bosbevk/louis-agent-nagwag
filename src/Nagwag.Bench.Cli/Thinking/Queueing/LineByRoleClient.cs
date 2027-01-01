using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Bench.Cli.Thinking.Queueing;

/// <summary>
/// The client of a model on this computer that both agents may ask. What reads a photo goes by the Looking agent's line
/// and all else by the Manager agent's, so neither ever waits for the other.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="looking">The client whose questions wait in the Looking agent's line.</param>
/// <param name="manager">The same model's, whose questions wait in the Manager agent's.</param>
internal sealed class LineByRoleClient(IChatClient looking, IChatClient manager) : DelegatingChatClient(manager)
{
    /// <summary>The client for the question that is asked now.</summary>
    private IChatClient Asked => ReadingTime.Now is null ? InnerClient : looking;

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Asked.GetResponseAsync(messages, options, cancellationToken);

    /// <inheritdoc />
    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Asked.GetStreamingResponseAsync(messages, options, cancellationToken);
}
