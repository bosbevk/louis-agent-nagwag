using Nagwag.Devices.Service.Frames.Strip.Joining;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// How long a photo waits for its strip, how large it may be to get one, and how much larger the strip may make it.
/// </summary>
public sealed record StripLimits(TimeSpan LongestWait, int MostPhotoBytes, int MostMoreBytes)
{
    /// <summary>Two seconds, and the sizes the joining itself holds to.</summary>
    public static StripLimits Default { get; } =
        new(TimeSpan.FromSeconds(2), StripJoiner.MostPhotoBytes, StripJoiner.MostMoreBytes);
}
