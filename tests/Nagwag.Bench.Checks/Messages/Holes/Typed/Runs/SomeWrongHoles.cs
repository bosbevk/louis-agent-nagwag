namespace Nagwag.Bench.Checks.Messages.Holes.Typed.Runs;

/// <summary>How many lines went wrong, of how many.</summary>
public sealed record SomeWrongHoles(int Wrong, int Lines);
