namespace Nagwag.Devices.Contract.Camera.Pictures.Reported;

/// <summary>A width and a height in pixels, of a picture or of a part of the sensor.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PixelSize(int Width, int Height);
