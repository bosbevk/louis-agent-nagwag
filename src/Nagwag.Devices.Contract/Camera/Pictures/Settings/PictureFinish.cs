namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>How one picture is asked to be finished after the light has reached the sensor.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PictureFinish
{
    /// <summary>How much the edges are sharpened: 0 not at all, and 1 as usual.</summary>
    public double Sharpness { get; init; } = 1;
}
