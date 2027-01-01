using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;
using Nagwag.Bench.Cli.ModelView.Claims.Words;

namespace Nagwag.Bench.Cli.ModelView.Claims;

/// <summary>
/// A model's client that lets no answer in the chat say how it is at the Eye now, how the Eye itself is or that nothing
/// was there earlier, while no tool told so since the person's message. Such a sentence is held back with all behind
/// it, and the tool is called in its place, so the model answers from that. What an answer then leaves out that it had
/// to say, the program adds.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). Each sentence goes on as soon as it is whole, so no other answer waits. The watch's own
/// turns and the readers don't have the chat's tools, and are left alone.
/// </remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="tellLastSeen">Who the watch saw last and when, while somebody counts as there; empty else.</param>
/// <param name="findLog">Finds the log once an answer was held back; left out, the program's own.</param>
internal sealed class ClaimGuardClient(IChatClient inner, Func<string> tellLastSeen, Func<ILogger>? findLog = null)
    : DelegatingChatClient(inner)
{
    private readonly Func<ILogger> _findLog = findLog ?? AgentLogging.For<ClaimGuardClient>;
    private readonly OwedWords _owed = new(tellLastSeen);

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        return new ChatTurn(sent, options).IsChat
            ? GetStreamingResponseAsync(sent, options, cancellationToken).ToChatResponseAsync(cancellationToken)
            : base.GetResponseAsync(sent, options, cancellationToken);
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        var turn = new ChatTurn(sent, options);
        var updates = base.GetStreamingResponseAsync(sent, options, cancellationToken);
        if (!turn.IsChat)
        {
            await foreach (var update in updates) yield return update;
            yield break;
        }

        var read = new ReadWords(turn.Said);
        var held = new HeldWords(sentence => read.Has(sentence) ? null : turn.FindClaim(sentence),
            sentence => read.Has(sentence) ? "" : TrimmedWords.Trim(sentence, turn));
        var calls = false;
        ChatResponseUpdate? last = null;
        await foreach (var update in updates)
        {
            calls |= update.Contents.OfType<FunctionCallContent>().Any();
            update.Contents = [.. update.Contents.SelectMany(held.Take)];
            last = update;
            yield return update;
        }

        var before = held.Passed;
        var rest = held.TakeRest();
        // Words before a call aren't the answer yet.
        if (held.Claim is null && !calls) rest = _owed.AddTo(turn, before, rest);
        List<AIContent> end = [.. HeldWords.ToContent(rest)];
        if (held.Claim is { } claim && !calls) end.Add(CallInstead(turn, claim));
        if (end.Count == 0) yield break;

        yield return new ChatResponseUpdate(ChatRole.Assistant, end)
        {
            MessageId = last?.MessageId,
            ResponseId = last?.ResponseId
        };
    }

    /// <summary>A call that tells what was claimed, or where there is none, that nothing can be said.</summary>
    private AIContent CallInstead(ChatTurn turn, ClaimKind claim)
    {
        _findLog().Log(LogLevel.Information, ModelLogMessage.NothingReadYet);
        return turn.FindCall(claim) is { } call
            ? call
            : new TextContent(MessageText.Format(NowText.NothingToReadBy));
    }
}
