namespace Nagwag.Bench.Checks.Messages.Holes.Judging.Verdicts;

/// <summary>How many answers got a mark, of how many, and why the rest didn't.</summary>
public sealed record TrialNotFinishedHoles(int Marked, int Answers, string Reason);
