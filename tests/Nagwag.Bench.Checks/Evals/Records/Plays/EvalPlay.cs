using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;

namespace Nagwag.Bench.Checks.Evals.Records.Plays;

/// <summary>One play of a conversation, whole: each of its turns, marked.</summary>
public sealed record EvalPlay(IReadOnlyList<MarkedTurn> Turns)
{
    /// <summary>Whether every fact was met in every turn. A play with nothing marked never passes.</summary>
    public bool Passed => Turns.Count > 0 && Turns.All(turn => turn.Marks.Count > 0) && !Missed.Any();

    /// <summary>The marks of the facts that weren't met.</summary>
    internal IEnumerable<FactMark> Missed => Turns.SelectMany(turn => turn.Marks).Where(mark => !mark.Met);

    /// <summary>The play of this conversation in which this happened, turn by turn.</summary>
    public static EvalPlay Of(EvalConversation conversation, IReadOnlyList<PlayedTurn> played)
    {
        // A turn with no other half would drop out of the pairs below without a word.
        if (played.Count != conversation.Turns.Count) throw new ArgumentException(null, nameof(played));

        return new EvalPlay([.. conversation.Turns.Zip(played, MarkedTurn.Of)]);
    }
}
