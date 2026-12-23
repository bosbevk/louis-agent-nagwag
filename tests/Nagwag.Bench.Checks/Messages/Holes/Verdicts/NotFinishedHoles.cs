namespace Nagwag.Bench.Checks.Messages.Holes.Verdicts;

/// <summary>How many plays were measured before the run stopped, of how many, and why it stopped.</summary>
public sealed record NotFinishedHoles(int Measured, int Plays, string? Reason);
