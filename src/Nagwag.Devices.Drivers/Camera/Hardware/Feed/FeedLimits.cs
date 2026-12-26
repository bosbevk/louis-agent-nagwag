namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>The limits of a camera that is kept open, which no setting reaches.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record FeedLimits
{
    /// <summary>The provisional limits until the bench measures the open camera on the eye's board.</summary>
    // 120 ms is the longest exposure the sensor's own tuning file lets the camera pick by itself. A longer one set by
    // hand would need a longer limit.
    public static FeedLimits Provisional { get; } = new(longestExposure: TimeSpan.FromMilliseconds(120));

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public FeedLimits(TimeSpan longestExposure)
    {
        if (longestExposure <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(longestExposure));

        LongestExposure = longestExposure;
    }

    /// <summary>
    /// The longest one picture's exposure lasts. A picture counts as taken after a call only when it is at least this
    /// much later, since one that came sooner may have begun before the call.
    /// </summary>
    public TimeSpan LongestExposure { get; }
}
