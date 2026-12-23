using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;

namespace Nagwag.Bench.Checks.Evals.Records.Plays;

/// <summary>One turn of a play: what he typed, what happened, and a mark for each fact.</summary>
public sealed record MarkedTurn(string Says, PlayedTurn Played, IReadOnlyList<FactMark> Marks)
{
    /// <summary>What happened in this turn, held against what should have.</summary>
    public static MarkedTurn Of(EvalTurn expected, PlayedTurn played) =>
        new(expected.Says, played, TurnFacts.Of(expected, played));
}
