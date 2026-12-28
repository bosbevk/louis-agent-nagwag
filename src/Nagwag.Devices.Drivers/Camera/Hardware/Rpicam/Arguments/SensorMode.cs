using System.Globalization;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

/// <summary>One way the camera's sensor can be read: how many pixels it gives, and in how many bits each.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SensorMode(int Width, int Height, int BitDepth)
{
    /// <summary>
    /// Every pixel the Camera Module 3's sensor has. The other ways join them in fours or see only the middle.
    /// </summary>
    public static SensorMode Full { get; } = new(4608, 2592, 10);

    /// <summary>This way as the still utility reads it.</summary>
    public string ToArgument() => string.Create(CultureInfo.InvariantCulture, $"{Width}:{Height}:{BitDepth}");
}
