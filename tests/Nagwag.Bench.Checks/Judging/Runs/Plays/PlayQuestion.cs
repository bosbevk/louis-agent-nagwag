using Nagwag.Bench.Checks.Judging.Marks;

namespace Nagwag.Bench.Checks.Judging.Runs.Plays;

/// <summary>One thing the judge is asked about a play of the agent.</summary>
/// <param name="Play">The play's number in its run, from 1.</param>
/// <param name="Turn">The number of the turn that is marked, from 1.</param>
/// <param name="FactsMet">Whether code found every fact of that play met. The judge is never told.</param>
/// <param name="Ask">What it is asked, with all it reads.</param>
public sealed record PlayQuestion(int Play, int Turn, bool FactsMet, CriterionAsk Ask);
