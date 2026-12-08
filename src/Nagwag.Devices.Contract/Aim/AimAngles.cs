namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// Where a head faces, as a pan and a tilt in whole degrees from its calibrated home. A pan's 0 is straight ahead,
/// negative to the left; a tilt's 0 is the installed home viewing angle, not necessarily level, negative downward.
/// A head is aimed at both together, so it is never told half a move.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://martinfowler.com/bliki/ValueObject.html">Fowler: Value Object</seealso>
public sealed record AimAngles(int PanDegrees, int TiltDegrees)
{
    /// <summary>The calibrated home: straight ahead, at the installed viewing angle.</summary>
    public static AimAngles Home { get; } = new(0, 0);
}
