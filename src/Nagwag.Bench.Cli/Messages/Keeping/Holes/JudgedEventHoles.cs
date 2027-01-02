namespace Nagwag.Bench.Cli.Messages.Keeping.Holes;

/// <summary>An event that is over, how many photos it has, and how many of them have nothing on them.</summary>
public sealed record JudgedEventHoles(string EventAtUtc, int Photos, int Empty);
