using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Sections.Keeping;

/// <summary>What each number of <see cref="KeptPhotosOptions"/> may be.</summary>
public static class KeptPhotosRanges
{
    /// <summary>How many days an event may stay.</summary>
    public static AllowedRange<int> Days { get; } = new(1, 365);

    /// <summary>How many gigabytes all of them may take.</summary>
    public static AllowedRange<int> Gigabytes { get; } = new(1, 2000);
}
