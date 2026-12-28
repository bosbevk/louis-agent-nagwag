namespace Nagwag.Devices.Contract.Camera.Pictures.Reported;

/// <summary>
/// What the camera says of one picture's framing: the part of the view it really shows, how many of the sensor's own
/// pixels that part has, and the picture's size. A picture with more pixels than its part has holds no more detail.
/// Each is empty when the camera didn't say.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FramingReading(ViewArea? Shown, PixelSize? RealPixels, PixelSize? Size)
{
    /// <summary>The reading of a camera that said nothing of how it framed the picture.</summary>
    public static FramingReading NotSaid { get; } = new(null, null, null);
}
