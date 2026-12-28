using LouisAgent.Core.Llm.Thinking;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A provider's way with a resumed chat's thinking, asked with options that want no text of it. A provider may write
/// its thinking setting here, before the request reaches its client.
/// </summary>
/// <param name="inner">The provider's own way.</param>
internal sealed class UnshownStaleThinking(IStaleThinking inner) : IStaleThinking
{
    /// <inheritdoc />
    public IReadOnlyList<ChatMessage> Restore(IReadOnlyList<ChatMessage> saved) => inner.Restore(saved);

    /// <inheritdoc />
    public ChatOptions Prepare(ChatOptions options) => inner.Prepare(UnshownThinkingClient.LeaveOut(options)!);
}
