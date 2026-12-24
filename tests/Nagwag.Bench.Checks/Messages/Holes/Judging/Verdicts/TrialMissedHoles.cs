namespace Nagwag.Bench.Checks.Messages.Holes.Judging.Verdicts;

/// <summary>How many answers were marked wrong, of how many, and their numbers.</summary>
public sealed record TrialMissedHoles(int Wrong, int Answers, string Numbers);
