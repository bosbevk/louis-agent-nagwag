namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>The limits of a camera that is kept open, which no setting reaches.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record FeedLimits
{
    /// <summary>The provisional limits until the bench measures the open camera on the eye's board.</summary>
    // 120 ms is the longest exposure the sensor's own tuning file lets the camera pick by itself. A longer one set by
    // hand would need a longer limit. The 7 s hold as long as the longest opening the bench measures is 3.5 s or less.
    public static FeedLimits Provisional { get; } = new(longestExposure: TimeSpan.FromMilliseconds(120),
        longestQuiet: TimeSpan.FromSeconds(2), longestOpening: TimeSpan.FromSeconds(7),
        longestWait: TimeSpan.FromSeconds(4));

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public FeedLimits(TimeSpan longestExposure, TimeSpan longestQuiet, TimeSpan longestOpening, TimeSpan longestWait)
    {
        if (longestExposure <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(longestExposure));

        // An open camera at work on its longest exposure isn't quiet, and a first picture takes longer than a next one.
        if (longestQuiet <= longestExposure) throw new ArgumentOutOfRangeException(nameof(longestQuiet));
        if (longestOpening <= longestQuiet) throw new ArgumentOutOfRangeException(nameof(longestOpening));

        // A camera gone silent is found by its silence, before anyone who waits for it runs out of time.
        if (longestWait <= longestQuiet) throw new ArgumentOutOfRangeException(nameof(longestWait));

        LongestExposure = longestExposure;
        LongestQuiet = longestQuiet;
        LongestOpening = longestOpening;
        LongestWait = longestWait;
    }

    /// <summary>
    /// The longest one picture's exposure lasts. A picture counts as taken after a call only when it is at least this
    /// much later, since one that came sooner may have begun before the call.
    /// </summary>
    public TimeSpan LongestExposure { get; }

    /// <summary>How long an open camera may give no picture before it is lost.</summary>
    public TimeSpan LongestQuiet { get; }

    /// <summary>How long an opening may take until the first picture that opens the camera.</summary>
    public TimeSpan LongestOpening { get; }

    /// <summary>
    /// How long a caller waits for a picture. An open camera that gave it none by then is lost, and one still opening
    /// when it was asked is busy.
    /// </summary>
    public TimeSpan LongestWait { get; }
}
