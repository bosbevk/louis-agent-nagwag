namespace Nagwag.Bench.Checks.Messages.Holes.Looking.Table;

/// <summary>What the run cost, what failed calls could have, and where it is kept.</summary>
public sealed record LookSpentHoles(string Dollars, string Failed, string Path);
