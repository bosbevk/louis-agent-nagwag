using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>
/// What each number of the spotter's settings may be that this program holds it to. The model's own numbers have their
/// ranges beside the model.
/// </summary>
public static class SpotterRanges
{
    /// <summary>
    /// The time of one look, which is its profile's <c>Timeout</c>. The framework's own ten minutes are far past it.
    /// </summary>
    public static AllowedRange<TimeSpan> LookTime { get; } = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10));

    /// <summary>The time its start may take, while the chat waits to open.</summary>
    public static AllowedRange<TimeSpan> StartTime { get; } = new(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(2));

    /// <summary>The threads it may use. Past half of this computer's processors it is held to that.</summary>
    public static AllowedRange<int> Threads { get; } = new(1, 32);
}
