namespace Nagwag.Bench.Checks.Messages.Holes.Verdicts;

/// <summary>How many plays missed a fact, of how many.</summary>
public sealed record SomeMissedHoles(int Missed, int Plays);
