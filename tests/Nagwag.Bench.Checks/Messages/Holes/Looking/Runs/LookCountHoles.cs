namespace Nagwag.Bench.Checks.Messages.Holes.Looking.Runs;

/// <summary>The calls one model would get, and the most they can cost.</summary>
public sealed record LookCountHoles(string Model, int Calls, string Dollars);
