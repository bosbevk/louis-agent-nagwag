namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// How far a head may move on each axis: a pan range and a tilt range, each checked on its own ends with no symmetry
/// assumed. Ask it whether an aim is allowed before the head is told to face it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record AimReach(AngleRange Pan, AngleRange Tilt)
{
    /// <summary>
    /// Whether the head may face this aim: its pan inside the pan range and its tilt inside the tilt's.
    /// </summary>
    public bool Allows(AimAngles aim) => Pan.Allows(aim.PanDegrees) && Tilt.Allows(aim.TiltDegrees);

    /// <summary>
    /// The aim nearest this one that the reach allows: each axis kept when inside its range, or brought to its
    /// range's nearest end.
    /// </summary>
    public AimAngles Nearest(AimAngles aim) => new(Pan.Nearest(aim.PanDegrees), Tilt.Nearest(aim.TiltDegrees));

    /// <summary>The range of this axis.</summary>
    public AngleRange For(AimAxis axis) => axis switch
    {
        AimAxis.Pan => Pan,
        AimAxis.Tilt => Tilt,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };
}
