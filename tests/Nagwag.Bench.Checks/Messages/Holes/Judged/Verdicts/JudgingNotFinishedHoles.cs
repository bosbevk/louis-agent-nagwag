namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Verdicts;

/// <summary>How many marks were given, of how many, and why the rest weren't.</summary>
public sealed record JudgingNotFinishedHoles(int Marked, int Marks, string Reason);
