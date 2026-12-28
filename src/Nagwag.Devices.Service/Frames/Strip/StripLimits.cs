using Nagwag.Devices.Service.Frames.Strip.Joining;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// How long a photo waits for its strip, how large it may be to get one, and how much larger the strip may make it.
/// </summary>
/// <param name="LongestWait">The longest a drawing may take.</param>
/// <param name="ShortestWait">The least time a drawing is begun for. With less left, there is none.</param>
/// <param name="LatestEnd">How long after its call came in a strip may still be drawn.</param>
/// <param name="MostPhotoBytes">The largest photo that gets one.</param>
/// <param name="MostMoreBytes">The most a strip may add.</param>
public sealed record StripLimits(
    TimeSpan LongestWait, TimeSpan ShortestWait, TimeSpan LatestEnd, int MostPhotoBytes, int MostMoreBytes)
{
    /// <summary>Two seconds, until ten after the call, and the sizes the joining itself holds to.</summary>
    // Whoever asks for a photo gives the Eye eleven seconds, in code of its own. A slow photo alone may need a little
    // over ten of them, so no strip is drawn past ten and none can ever make the longest answer longer. No setting
    // moves this, since one that did would lose the photo for its strip's sake.
    // On the Eye's own board the first drawing after a start took 1.18 seconds at most, each later one 0.21 to 0.73. So
    // with less than three quarters of a second left none is begun, since it could hold the photo up for nothing.
    public static StripLimits Default { get; } =
        new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(0.75), TimeSpan.FromSeconds(10),
            StripJoiner.MostPhotoBytes, StripJoiner.MostMoreBytes);

    /// <summary>
    /// How long a drawing may take that begins this long after its call came in, or nothing when it is too late.
    /// </summary>
    public TimeSpan? FindWaitAfter(TimeSpan sinceTheCall)
    {
        var left = LatestEnd - sinceTheCall;
        if (left < ShortestWait) return null;

        return left < LongestWait ? left : LongestWait;
    }
}
