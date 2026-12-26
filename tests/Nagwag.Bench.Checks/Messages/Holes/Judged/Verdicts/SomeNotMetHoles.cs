namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Verdicts;

/// <summary>How many marks are "not met", of how many, and the numbers of the plays they are in.</summary>
public sealed record SomeNotMetHoles(int NotMet, int Marks, string Plays);
