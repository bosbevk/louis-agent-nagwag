namespace Nagwag.Bench.Cli.Messages.Keeping.Holes.Losing;

/// <summary>How many photos were lost, and why, in words that end the sentence.</summary>
public sealed record ManyLostHoles(long Photos, string Why);
