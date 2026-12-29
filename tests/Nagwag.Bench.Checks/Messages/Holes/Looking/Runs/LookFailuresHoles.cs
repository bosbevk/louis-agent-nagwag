namespace Nagwag.Bench.Checks.Messages.Holes.Looking.Runs;

/// <summary>How many calls failed in a row, and how the last one did.</summary>
public sealed record LookFailuresHoles(int Count, string Reason);
