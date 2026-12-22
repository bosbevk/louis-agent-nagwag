namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// How far one axis of a mount may turn, in whole degrees from its home angle. Ask it whether an angle is allowed
/// before the mount is told to face it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record AngleRange
{
    /// <summary>
    /// A range from its lowest angle to its highest. One whose lowest is above its highest is refused.
    /// </summary>
    public AngleRange(int minDegrees, int maxDegrees)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minDegrees, maxDegrees, nameof(MinDegrees));

        MinDegrees = minDegrees;
        MaxDegrees = maxDegrees;
    }

    /// <summary>The lowest angle the axis may face.</summary>
    public int MinDegrees { get; }

    /// <summary>The highest angle the axis may face.</summary>
    public int MaxDegrees { get; }

    /// <summary>Whether the axis can't turn at all: its lowest and highest are the same angle.</summary>
    public bool IsFixed => MinDegrees == MaxDegrees;

    /// <summary>Whether the axis may face this angle. Both ends of the range are allowed.</summary>
    public bool Allows(int degrees) => degrees >= MinDegrees && degrees <= MaxDegrees;

    /// <summary>This angle when the range allows it, else the range's end nearer to it.</summary>
    public int Nearest(int degrees) => Math.Clamp(degrees, MinDegrees, MaxDegrees);
}
