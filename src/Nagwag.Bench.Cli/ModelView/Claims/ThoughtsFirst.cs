using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.ModelView.Claims;

/// <summary>
/// The chat as the model is sent it, with a yes the program said before the model thought put behind that thought.
/// A provider signs a thought with all that stood before it, and refuses a request in which that is not the same, or
/// in which an answer ends in a thought.
/// </summary>
internal static class ThoughtsFirst
{
    /// <summary>These messages, each answer with such a yes in that order, and none ending in a thought.</summary>
    public static List<ChatMessage> Put(IReadOnlyList<ChatMessage> sent)
    {
        List<ChatMessage> put = [];
        var isBehindYes = false;
        for (var at = 0; at < sent.Count; at++)
        {
            var message = sent[at];
            if (message.Role == ChatRole.User) isBehindYes = ChatTurn.HasYesAtOnce(AskedLine.In(message.Text));
            if (!isBehindYes || message.Role != ChatRole.Assistant)
            {
                put.Add(message);
                continue;
            }

            // The yes is the first thing of the whole turn, and may be kept as a message of its own.
            var answer = sent.Skip(at).TakeWhile(one => one.Role == ChatRole.Assistant).ToList();
            put.AddRange(PutInOrder(answer));
            at += answer.Count - 1;
            isBehindYes = false;
        }

        return [.. put.Select(EndInWords).OfType<ChatMessage>()];
    }

    /// <summary>
    /// This message without thoughts at its end, where all that was said behind them was left out; none when nothing
    /// else is in it.
    /// </summary>
    private static ChatMessage? EndInWords(ChatMessage message)
    {
        if (message.Contents is not [.., TextReasoningContent]) return message;

        var last = message.Contents.Index().LastOrDefault(piece => piece.Item is not TextReasoningContent);
        if (last.Item is null) return null;

        var copy = message.Clone();
        copy.Contents = [.. message.Contents.Take(last.Index + 1)];
        return copy;
    }

    /// <summary>One answer with the words before its first thought put behind that, if it has one.</summary>
    private static IReadOnlyList<ChatMessage> PutInOrder(IReadOnlyList<ChatMessage> answer)
    {
        var pieces = answer.SelectMany(message => message.Contents).ToList();
        var before = pieces.TakeWhile(piece => piece is not TextReasoningContent).ToList();
        if (before.Count == 0 || before.Count == pieces.Count) return answer;

        var thoughts = pieces.Skip(before.Count).TakeWhile(piece => piece is TextReasoningContent).ToList();
        var whole = answer[^1].Clone();
        whole.Contents = [.. thoughts, .. before, .. pieces.Skip(before.Count + thoughts.Count)];
        return [whole];
    }
}
