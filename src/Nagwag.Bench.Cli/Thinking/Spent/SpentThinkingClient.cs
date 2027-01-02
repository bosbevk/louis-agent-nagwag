using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;

namespace Nagwag.Bench.Cli.Thinking.Spent;

/// <summary>
/// The client of a model on a server the person starts. An answer that came whole as a thought is given as the answer;
/// when it was spent on thinking, the log says how to start the server, and never a word of the model's.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="findLog">Finds the log once there is something to say.</param>
internal sealed class SpentThinkingClient(IChatClient inner, Func<ILogger> findLog) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        var seen = new SeenAnswer();
        foreach (var message in response.Messages) seen.Add(message.Contents, response.FinishReason);
        if (seen.WasSpentOnThinking && response.FinishReason != ChatFinishReason.Length)
            seen.Add(TakeFromThoughts(response, options), response.FinishReason);

        Tell(seen);
        return response;
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var seen = new SeenAnswer();
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            seen.Add(update.Contents, update.FinishReason);
            yield return update;
        }

        Tell(seen);
    }

    /// <summary>Puts the form in the answer's place when it came whole as a thought, and gives it.</summary>
    private static IList<AIContent> TakeFromThoughts(ChatResponse response, ChatOptions? options)
    {
        foreach (var message in response.Messages)
        {
            if (ThoughtForm.Find(message.Contents, options?.ResponseFormat) is { } form)
                return message.Contents = [new TextContent(form)];
        }

        return [];
    }

    private void Tell(SeenAnswer seen)
    {
        if (seen.WasSpentOnThinking) findLog().Log(LogLevel.Warning, ModelLogMessage.SpentOnThinking);
    }

    /// <summary>What came of one answer so far.</summary>
    private sealed class SeenAnswer
    {
        private bool _hasAnswer;
        private bool _hasThought;
        private bool _isCut;

        /// <summary>Whether nothing was said or called, while it thought or ran out of room.</summary>
        public bool WasSpentOnThinking => !_hasAnswer && (_hasThought || _isCut);

        /// <summary>Takes these pieces in, and why the answer ended when it did.</summary>
        public void Add(IList<AIContent> pieces, ChatFinishReason? end)
        {
            _hasAnswer |= pieces.Any(piece => piece is FunctionCallContent ||
                                              (piece is TextContent text && !string.IsNullOrWhiteSpace(text.Text)));
            _hasThought |= pieces.Any(piece => piece is TextReasoningContent { Text.Length: > 0 });
            _isCut |= end == ChatFinishReason.Length;
        }
    }
}
