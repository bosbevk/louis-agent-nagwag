using LouisAgent.Evals.Grading;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Runs.Plays;

namespace Nagwag.Bench.Checks.Judging.Runs;

/// <summary>What the judge made of one play of the agent, beside what code found in it.</summary>
/// <param name="Play">The play's number in its run, from 1.</param>
/// <param name="Turn">The number of the turn that was marked, from 1.</param>
/// <param name="Answer">All the agent said in that turn, as the judge read it.</param>
/// <param name="FactsMet">Whether code found every fact of the play met. The judge's mark never changes it.</param>
/// <param name="Given">The mark the judge gave.</param>
public sealed record PlayMark(int Play, int Turn, string Answer, bool FactsMet, CriterionMark Given)
{
    /// <summary>What came of this question.</summary>
    public static PlayMark Of(PlayQuestion question, JudgedMark? given) =>
        new(question.Play, question.Turn, question.Ask.Conversation[^1].Answer, question.FactsMet,
            CriterionMark.Of(question.Ask, given));
}
