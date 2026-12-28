using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model's client that asks for no text of the thinking. The model thinks as hard as it was asked to, and the block
/// that stands for a thought still comes back, to be sent on with the history.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
internal sealed class UnshownThinkingClient(IChatClient inner) : DelegatingChatClient(inner)
{
    /// <summary>These options, or a copy of them that asks for no text of the thinking.</summary>
    public static ChatOptions? LeaveOut(ChatOptions? options)
    {
        if (options?.Reasoning is not { } reasoning) return options;

        var copy = options.Clone();
        copy.Reasoning = new ReasoningOptions { Effort = reasoning.Effort, Output = ReasoningOutput.None };
        return copy;
    }

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(messages, LeaveOut(options), cancellationToken);

    /// <inheritdoc />
    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetStreamingResponseAsync(messages, LeaveOut(options), cancellationToken);
}
