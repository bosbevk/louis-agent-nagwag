namespace Nagwag.Bench.Checks.Messages.Holes.Timing;

/// <summary>What one row of looks came to, its times in milliseconds.</summary>
public sealed record RowTimedHoles(int Threads, string How, int Looks, long Middle, long Most, long Slowest,
    string Own, string Others);
