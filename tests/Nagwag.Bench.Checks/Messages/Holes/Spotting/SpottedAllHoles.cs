namespace Nagwag.Bench.Checks.Messages.Holes.Spotting;

/// <summary>How many photos were looked at, of how many, with the middle and the slowest time of a look.</summary>
public sealed record SpottedAllHoles(int Looked, long Photos, long Middle, long Slowest);
