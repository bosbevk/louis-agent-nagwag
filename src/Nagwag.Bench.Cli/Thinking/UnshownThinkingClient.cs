using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model's client that asks for no text of the thinking, and passes none on when it comes all the same. The model
/// thinks as hard as it was asked to, and the signed block that stands for a thought still comes back, to be sent on
/// with the history.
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
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, LeaveOut(options), cancellationToken);
        foreach (var message in response.Messages)
            message.Contents = WithoutThoughts(message.Contents);
        return response;
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var update in base.GetStreamingResponseAsync(messages, LeaveOut(options), cancellationToken))
        {
            // One that held only a thought goes on empty, since it may carry what the reply is called and why it ended.
            update.Contents = WithoutThoughts(update.Contents);
            yield return update;
        }
    }

    /// <summary>These pieces of a reply without any thought that is only text.</summary>
    private static IList<AIContent> WithoutThoughts(IList<AIContent> contents) =>
        contents.Any(IsThoughtInText) ? [.. contents.Where(piece => !IsThoughtInText(piece))] : contents;

    /// <summary>Whether this is a thought written out, with no signature its provider would want back.</summary>
    private static bool IsThoughtInText(AIContent piece) =>
        piece is TextReasoningContent { Text.Length: > 0 } thought && string.IsNullOrEmpty(thought.ProtectedData);
}
