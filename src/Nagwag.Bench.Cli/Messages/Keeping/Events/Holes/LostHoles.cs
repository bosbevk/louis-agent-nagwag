namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;

/// <summary>How many photos were lost, why, and when that was last seen.</summary>
public sealed record LostHoles(string Photos, string Why, string At);
