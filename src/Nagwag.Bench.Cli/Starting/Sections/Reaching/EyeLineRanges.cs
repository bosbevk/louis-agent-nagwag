using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Sections.Reaching;

/// <summary>What each number of <see cref="EyeLineOptions"/> may be.</summary>
public static class EyeLineRanges
{
    public static AllowedRange<int> EyePort { get; } = new(1, 65535);

    public static AllowedRange<TimeSpan> Patience { get; } = new(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1));

    public static AllowedRange<TimeSpan> ConnectTime { get; } =
        new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(30));

    public static AllowedRange<TimeSpan> AliveEvery { get; } =
        new(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1));

    public static AllowedRange<int> AliveMisses { get; } = new(1, 10);

    public static AllowedRange<TimeSpan> RetryAfter { get; } =
        new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30));

    public static AllowedRange<TimeSpan> RetryAtMost { get; } =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10));

    public static AllowedRange<TimeSpan> StartRetryAtMost { get; } =
        new(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(5));
}
