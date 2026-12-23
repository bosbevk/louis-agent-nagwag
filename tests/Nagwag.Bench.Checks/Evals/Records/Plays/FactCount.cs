namespace Nagwag.Bench.Checks.Evals.Records.Plays;

/// <summary>How often one fact was met, of the times it was looked at.</summary>
public sealed record FactCount(string Fact, int Met, int Of);
