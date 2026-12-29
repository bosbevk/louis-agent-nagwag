namespace Nagwag.Bench.Checks.Messages.Holes.Looking.Table;

/// <summary>A call that was wrong, and the files to look at.</summary>
public sealed record LookWrongHoles(string Model, string Story, string Case, string Files);
