using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Health;

/// <summary>How long a whole read of the Eye's health may take and how many bytes its reply may hold.</summary>
public sealed record EyeHealthLimits(TimeSpan Patience, int ReplyBytes)
{
    /// <summary>The limits a program runs with. A true health takes fewer than five thousand bytes.</summary>
    public static EyeHealthLimits Default { get; } = new(Patience: TimeSpan.FromSeconds(5), ReplyBytes: 16 * 1024);

    /// <summary>How short or long a person may make the wait for the Eye's health.</summary>
    public static AllowedRange<TimeSpan> PatienceRange { get; } =
        new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(15));

    /// <summary>The bounds of the biggest reply.</summary>
    public static AllowedRange<int> ReplyBytesRange { get; } = new(8 * 1024, 64 * 1024);
}
