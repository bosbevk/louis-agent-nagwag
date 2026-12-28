namespace Nagwag.Devices.Contract.Camera.Pictures.Settings;

/// <summary>How much lighter or darker one picture is asked to be than the camera would make it by itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PictureLight
{
    /// <summary>
    /// In exposure steps, where one is half or double the light: below 0 darker, above it lighter, and 0 as the camera
    /// judges.
    /// </summary>
    public double Ev { get; init; }
}
