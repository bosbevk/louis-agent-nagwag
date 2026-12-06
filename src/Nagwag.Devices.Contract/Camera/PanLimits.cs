namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// How far a camera may turn, in whole degrees from straight ahead, negative to the left. Ask it whether an angle is
/// allowed before the camera is told to face it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record PanLimits
{
    /// <summary>
    /// A range from its lowest angle to its highest. One whose lowest is above its highest is refused.
    /// </summary>
    public PanLimits(int minDegrees, int maxDegrees)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minDegrees, maxDegrees, nameof(MinDegrees));

        MinDegrees = minDegrees;
        MaxDegrees = maxDegrees;
    }

    /// <summary>The furthest left the camera may face.</summary>
    public int MinDegrees { get; }

    /// <summary>The furthest right the camera may face.</summary>
    public int MaxDegrees { get; }

    /// <summary>Whether the camera may face this angle. Both ends of the range are allowed.</summary>
    public bool Allows(int degrees) => degrees >= MinDegrees && degrees <= MaxDegrees;
}
