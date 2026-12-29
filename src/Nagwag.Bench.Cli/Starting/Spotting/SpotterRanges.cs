using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>What each number of the spotter's settings may be.</summary>
public static class SpotterRanges
{
    /// <summary>
    /// The time of one look, which is its profile's <c>Timeout</c>. The framework's own ten minutes are far past it.
    /// </summary>
    public static AllowedRange<TimeSpan> LookTime { get; } = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10));

    /// <summary>The threads it may use. Past half of this computer's processors it is held to that.</summary>
    public static AllowedRange<int> Threads { get; } = new(1, 32);

    /// <summary>The score that makes a box. Under the least, shadows and shelves would be people.</summary>
    public static AllowedRange<double> BoxScore { get; } = new(0.3, 0.9);

    /// <summary>The score that calls for a look, as long as it is lower than the one that makes a box.</summary>
    public static AllowedRange<double> FaintScore { get; } = new(0.05, 0.9);
}
