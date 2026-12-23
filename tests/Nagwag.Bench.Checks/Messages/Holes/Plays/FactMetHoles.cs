namespace Nagwag.Bench.Checks.Messages.Holes.Plays;

/// <summary>A fact, and how often it was met of the times it was looked at.</summary>
public sealed record FactMetHoles(string Fact, int Met, int Of);
