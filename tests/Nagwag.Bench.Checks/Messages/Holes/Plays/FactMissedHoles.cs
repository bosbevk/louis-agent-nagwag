namespace Nagwag.Bench.Checks.Messages.Holes.Plays;

/// <summary>A fact that wasn't met, and what was seen.</summary>
public sealed record FactMissedHoles(string Fact, string Reason);
