using LouisAgent.Evals.Grading;

namespace Nagwag.Bench.Checks.Judging.Marks;

/// <summary>What came of asking the judge for one criterion, as a run's file keeps it.</summary>
/// <param name="Criterion">What it was asked, word for word.</param>
/// <param name="Met">Whether it is met. None means that the judge gave no mark, and never "not met".</param>
/// <param name="Reason">Why, in the judge's words.</param>
/// <param name="Cost">
/// What the mark cost in US dollars. None is an unknown cost, never nothing, and so it is when no mark was given.
/// </param>
public sealed record CriterionMark(string Criterion, bool? Met, string? Reason, decimal? Cost)
{
    /// <summary>The mark the judge gave to this question, or that it gave none.</summary>
    public static CriterionMark Of(CriterionAsk ask, JudgedMark? given) =>
        new(ask.Criterion, given?.Mark.Met, given?.Mark.Reason, given?.Cost);
}
