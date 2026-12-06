namespace Nagwag.Devices.Service.Frames;

/// <summary>How many pictures the store keeps, how many bytes in all, and for how long.</summary>
public sealed record FrameLimits(int MaxFrames, long MaxBytes, TimeSpan MaxAge)
{
    /// <summary>The latest twenty, at most 16 MiB in all, each for ten minutes.</summary>
    public static FrameLimits Default { get; } =
        new(MaxFrames: 20, MaxBytes: 16 * 1024 * 1024, MaxAge: TimeSpan.FromMinutes(10));
}
