using LouisAgent.Abstractions.Messages;
using LouisAgent.Evals.Contracts.Transcripts;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Testing.Chat;

namespace Nagwag.Bench.Checks.Judging;

/// <summary>
/// What the judge reads of a play: what he typed, what each tool was given and gave back, and the answer.
/// </summary>
public static class Transcripts
{
    /// <summary>The play's turns up to and including this one, which counts from 1.</summary>
    public static IReadOnlyList<TurnTranscript> Of(EvalPlay play, int marked)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(marked, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(marked, play.Turns.Count);

        return [.. play.Turns.Take(marked).Select(Of)];
    }

    /// <summary>One turn. How long it took was never kept, and the judge doesn't read it.</summary>
    private static TurnTranscript Of(MarkedTurn turn)
    {
        // Every piece, and not only the last: a false claim made before a call is still one.
        var said = string.Join("\n\n", turn.Played.Said.Where(piece => !string.IsNullOrWhiteSpace(piece)));
        return new TurnTranscript(turn.Says, said, [.. turn.Played.Called.Select(Of)], TimeSpan.Zero);
    }

    /// <summary>One call. One that no answer came to is a failed one, in words that say so.</summary>
    private static ToolCallTranscript Of(MadeCall call) => call.Result is { } result
        ? new ToolCallTranscript(call.Tool, call.Input, result, call.Failed)
        : new ToolCallTranscript(call.Tool, call.Input, MessageText.Format(JudgeToolMessage.NoAnswerCame), true);
}
