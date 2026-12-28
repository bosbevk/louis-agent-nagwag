using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Service.Frames;

/// <summary>How many pictures the store keeps, how many bytes in all, and for how long.</summary>
public sealed record FrameLimits(int MaxFrames, long MaxBytes, TimeSpan MaxAge)
{
    private const long MiB = 1024 * 1024;

    /// <summary>The latest twenty, at most 16 MiB in all, each for ten minutes.</summary>
    public static FrameLimits Default { get; } =
        Create(maxFrames: 20, maxBytes: 16 * MiB, maxAge: TimeSpan.FromMinutes(10));

    /// <summary>How long a picture may be kept: a minute to an hour.</summary>
    public static AllowedRange<TimeSpan> MaxAgeRange { get; } = new(TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));

    /// <summary>How many pictures may be kept at once: at least two.</summary>
    public static AllowedRange<int> MaxFramesRange { get; } = new(2, 100);

    /// <summary>
    /// How much memory the pictures may take: never under 16 MiB, so the two largest the camera can make both fit, and
    /// never over 32, since the Pi has 512 MB for everything and more hasn't been measured there.
    /// </summary>
    public static AllowedRange<long> MaxBytesRange { get; } = new(16 * MiB, 32 * MiB);

    /// <summary>The limits these three numbers make.</summary>
    public static FrameLimits Create(int maxFrames, long maxBytes, TimeSpan maxAge) =>
        new(maxFrames, maxBytes, maxAge);
}
