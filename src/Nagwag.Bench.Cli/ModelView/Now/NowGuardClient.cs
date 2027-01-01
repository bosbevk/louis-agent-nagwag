using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.ModelView.Now;

/// <summary>
/// A model's client that lets no answer in the chat say how it is at the Eye now while nothing was read since the
/// person's message. Such a sentence is held back with all behind it, and the sensors are read in its place, so the
/// model answers from that.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). Each sentence goes on as soon as it is whole, so no other answer waits. The watch's own
/// turns and the readers don't have the chat's tools, and are left alone.
/// </remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="findLog">Finds the log once an answer was held back; left out, the program's own.</param>
internal sealed partial class NowGuardClient(IChatClient inner, Func<ILogger>? findLog = null)
    : DelegatingChatClient(inner)
{
    private static readonly string ReadSensors = NameOf(DeviceTool.MotionGetPresence);

    /// <summary>The tools that tell how it is now. An answer after one of them rests on that.</summary>
    private static readonly string[] Seeing =
    [
        ReadSensors, NameOf(DeviceTool.ThermalGetHotspots), NameOf(DeviceTool.CameraCaptureFrame),
        nameof(ViewTools.DescribeView)
    ];

    private readonly Func<ILogger> _findLog = findLog ?? AgentLogging.For<NowGuardClient>;

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        return IsGuarded(sent, options)
            ? GetStreamingResponseAsync(sent, options, cancellationToken).ToChatResponseAsync(cancellationToken)
            : base.GetResponseAsync(sent, options, cancellationToken);
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        var updates = base.GetStreamingResponseAsync(sent, options, cancellationToken);
        if (!IsGuarded(sent, options))
        {
            await foreach (var update in updates) yield return update;
            yield break;
        }

        var held = new HeldWords(ToolsSince(sent).Count > 0);
        var calls = false;
        ChatResponseUpdate? last = null;
        await foreach (var update in updates)
        {
            calls |= update.Contents.OfType<FunctionCallContent>().Any();
            update.Contents = [.. update.Contents.SelectMany(held.Take)];
            last = update;
            yield return update;
        }

        List<AIContent> rest = [.. held.TakeRest()];
        if (held.IsClaim && !calls) rest.Add(ReadInstead(options));
        if (rest.Count == 0) yield break;

        yield return new ChatResponseUpdate(ChatRole.Assistant, rest)
        {
            MessageId = last?.MessageId, ResponseId = last?.ResponseId
        };
    }

    /// <summary>A call that reads the sensors, or where there is none, that nothing can be said.</summary>
    private AIContent ReadInstead(ChatOptions? options)
    {
        _findLog().Log(LogLevel.Information, ModelLogMessage.NothingReadYet);
        return options?.Tools?.Any(tool => tool.Name == ReadSensors) is true
            ? new FunctionCallContent($"call_{Guid.NewGuid():N}", ReadSensors, new Dictionary<string, object?>())
            : new TextContent(MessageText.Format(NowText.NothingToReadBy));
    }

    /// <summary>Whether this is the person's chat, and nothing told yet how it is now.</summary>
    private static bool IsGuarded(List<ChatMessage> sent, ChatOptions? options) =>
        options?.Tools?.Any(tool => tool.Name == nameof(PhotoTools.ShowPhoto)) is true &&
        !ToolsSince(sent).Intersect(Seeing).Any();

    /// <summary>The tools that answered since the person's last words.</summary>
    private static List<string> ToolsSince(List<ChatMessage> sent)
    {
        // A yes to a call is a message of the person's too, and has no words.
        var asked = sent.FindLastIndex(message => message.Role == ChatRole.User && message.Text.Length > 0);
        var turn = sent.Skip(asked + 1).SelectMany(message => message.Contents).ToList();
        var answered = turn.OfType<FunctionResultContent>().Select(answer => answer.CallId).ToHashSet();
        return
        [
            .. turn.OfType<FunctionCallContent>().Where(call => answered.Contains(call.CallId))
                .Select(call => call.Name)
        ];
    }

    private static string NameOf(DeviceTool tool) => ServerToolName.Of(BenchComposition.Eye, tool.Wire());

    /// <summary>The words of one answer, which go on a whole sentence at a time until one says how it is now.</summary>
    private sealed partial class HeldWords(bool hasLookedUp)
    {
        private string _pending = "";

        /// <summary>Whether a sentence said so. No words go on from there.</summary>
        public bool IsClaim { get; private set; }

        /// <summary>What can go on of this piece. Anything but words goes on behind the words before it.</summary>
        public IEnumerable<AIContent> Take(AIContent piece)
        {
            if (piece is not TextContent words) return [.. TakeRest(), piece];

            _pending += words.Text;
            var whole = SentenceEnd.Matches(_pending) is { Count: > 0 } ends ? ends[^1].Index + ends[^1].Length : 0;
            var done = _pending[..whole];
            _pending = _pending[whole..];
            return PassOn(done);
        }

        /// <summary>What can go on of the words without an end.</summary>
        public IEnumerable<AIContent> TakeRest()
        {
            var rest = _pending;
            _pending = "";
            return PassOn(rest);
        }

        private TextContent[] PassOn(string words)
        {
            var passed = "";
            foreach (var sentence in SentenceEnd.Split(words))
            {
                IsClaim |= NowClaims.IsIn(sentence, hasLookedUp);
                if (IsClaim) break;
                passed += sentence;
            }

            return passed.Length == 0 ? [] : [new TextContent(passed)];
        }

        /// <summary>The place behind a sentence and its blanks. A point within a number is none.</summary>
        [GeneratedRegex(@"(?<=[.!?]\s+|\n)(?=\S)")]
        private static partial Regex SentenceEnd { get; }
    }
}
