namespace Nagwag.Bench.Cli.Messages.Finding.Holes;

/// <summary>How long the person finder's look at an empty picture took, how it ended, and why, by a set name.</summary>
public sealed record WarmedUpHoles(long Milliseconds, string End, string Why);
