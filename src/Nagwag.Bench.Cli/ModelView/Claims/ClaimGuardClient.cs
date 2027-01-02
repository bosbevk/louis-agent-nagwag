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
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;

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

    /// <summary>Whether the Eye can't be heard, so that only the tools of the kept events are offered.</summary>
    public Func<bool> IsOfKeptAlone { get; init; } = () => false;

    /// <summary>Who the newest look showed, when a sensor's yes can still be of them; empty else.</summary>
    public Func<string> TellShownLately { get; init; } = () => "";

    /// <summary>Who the newest photos show at the moment it is asked.</summary>
    public Func<SeenLately> TellSeen { get; init; } = () => SeenLately.Nobody;

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        return ChatTurn.IsOfChat(options)
            ? GetStreamingResponseAsync(sent, options, cancellationToken).ToChatResponseAsync(cancellationToken)
            : base.GetResponseAsync(sent, options, cancellationToken);
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        var isOfChat = ChatTurn.IsOfChat(options);
        if (isOfChat && IsOfKeptAlone()) options = OfferKeptAlone(options!);
        var turn = new ChatTurn(sent, options)
        {
            IsChat = isOfChat,
            ShownLately = isOfChat ? TellShownLately() : "",
            TellSeen = TellSeen
        };
        if (turn.OfAWholeDay is { } ofAWholeDay)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, [ofAWholeDay]);
            yield break;
        }

        // It is so at this moment, and may not be any more once the model has thought.
        var yes = turn.YesAtOnce;
        if (yes.Length > 0) yield return new ChatResponseUpdate(ChatRole.Assistant, yes);

        var updates = base.GetStreamingResponseAsync(turn.IsChat ? ThoughtsFirst.Put(sent) : sent, options,
            cancellationToken);
        if (!turn.IsChat)
        {
            await foreach (var update in updates) yield return update;
            yield break;
        }

        var said = turn.Said + yes;
        var read = new ReadWords(said);
        var hasBegun = turn.IsYesSaid;
        var gap = hasBegun && !char.IsWhiteSpace(said[^1]) ? " " : "";
        var held = new HeldWords(sentence => read.Has(sentence) ? null : turn.FindClaim(sentence), Mend);
        var calls = false;
        ChatResponseUpdate? last = null;
        await foreach (var update in updates)
        {
            calls |= update.Contents.OfType<FunctionCallContent>().Any();
            update.Contents = [.. update.Contents.Select(turn.Widen).SelectMany(held.Take)];
            last = update;
            yield return update;
        }

        var before = held.Passed;
        var rest = held.TakeRest();
        // Words before a call aren't the answer yet.
        if (held.Claim is null && !calls) rest = _owed.AddTo(turn, yes + before, rest);
        if (rest.Length > 0 && !char.IsWhiteSpace(rest[0])) rest = gap + rest;
        List<AIContent> end = [.. HeldWords.ToContent(rest)];
        if (held.Claim is { } claim && !calls) end.Add(CallInstead(turn, claim));
        if (end.Count == 0) yield break;

        yield return new ChatResponseUpdate(ChatRole.Assistant, end)
        {
            MessageId = last?.MessageId,
            ResponseId = last?.ResponseId
        };

        string Mend(string sentence)
        {
            var left = read.Has(sentence) ? "" : TrimmedWords.Trim(sentence, turn);
            if (!hasBegun) left = TrimmedWords.PutYesFirst(left, turn);
            // One blank between two sentences, whoever wrote them.
            if (gap.Length > 0) left = left.TrimStart(' ');
            if (left.Length == 0) return "";
            if (char.IsWhiteSpace(left[0])) gap = "";

            hasBegun = true;
            (left, gap) = (gap + left, "");
            return left;
        }
    }

    /// <summary>The same request with no tool that needs the Eye.</summary>
    private static ChatOptions OfferKeptAlone(ChatOptions options)
    {
        var kept = options.Clone();
        kept.Tools = [.. (options.Tools ?? []).Where(tool => EventTools.Names.Contains(tool.Name))];
        return kept;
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
