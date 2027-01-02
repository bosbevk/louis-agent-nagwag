namespace Nagwag.Bench.Cli.Bar;

/// <summary>How the photos of this chat's watches fared so far.</summary>
/// <param name="Taken">Every photo the Eye took for them, the lost ones included.</param>
/// <param name="Lost">How many of those never arrived.</param>
/// <param name="LastReason">Why the last one was lost, in a word or two for the person; none when nobody knows.</param>
/// <param name="IsUnknown">Whether photos may be missing that nobody can count, as after the Eye started again.</param>
internal readonly record struct PhotoTally(int Taken, int Lost, string? LastReason, bool IsUnknown)
{
    /// <summary>How many are kept that no look was given.</summary>
    public int NotLooked { get; init; }

    /// <summary>The whole percentage that arrived, rounded down, so one lost photo never reads as 100.</summary>
    public int FindPercentArrived() => Taken <= Lost ? 0 : (int)((Taken - Lost) * 100L / Taken);
}
