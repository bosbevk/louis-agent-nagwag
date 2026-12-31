using Nagwag.Devices.Service.Frames;

namespace Nagwag.Devices.Service.Kept;

/// <summary>
/// How much room a watch's photos may take and for how long, how many one read gives, how many gaps are told apart,
/// and how many photos wait for their strip and for how long.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record KeptLimits(
    long MaxBytes, TimeSpan MaxAge, int MostInOneRead, int MostGaps, int MostWaiting, TimeSpan StripWithin)
{
    private const long MiB = 1024 * 1024;

    /// <summary>
    /// At most 12 MiB in all, each photo for ten minutes, four in one read and a hundred gaps. Four photos may wait for
    /// their strip, and each must have it within 15 seconds.
    /// </summary>
    public static KeptLimits Default { get; } =
        new(MaxBytes: 12 * MiB, FrameLimits.Default.MaxAge, MostInOneRead: 4, MostGaps: 100, MostWaiting: 4,
            StripWithin: TimeSpan.FromSeconds(15));

    /// <summary>
    /// The same where no photo may stay longer than this. It only ever makes a watch's photos go sooner.
    /// </summary>
    public static KeptLimits CreateWithin(TimeSpan maxAge) =>
        maxAge < Default.MaxAge ? Default with { MaxAge = maxAge } : Default;
}
