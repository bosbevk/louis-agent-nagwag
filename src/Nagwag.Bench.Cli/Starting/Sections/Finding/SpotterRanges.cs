using Nagwag.Devices.Contract.Ranges;
using Nagwag.Spotter.RfDetr;

namespace Nagwag.Bench.Cli.Starting.Sections.Finding;

/// <summary>What each number of <see cref="SpotterOptions"/> may be, but for the watch's own two.</summary>
public static class SpotterRanges
{
    public static AllowedRange<int> Threads { get; } = new(1, 64);

    public static AllowedRange<int> Card { get; } = new(0, 7);

    public static AllowedRange<double> BoxScore => RfDetrRanges.BoxScore;

    public static AllowedRange<TimeSpan> LongestLook { get; } =
        new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5));
}
