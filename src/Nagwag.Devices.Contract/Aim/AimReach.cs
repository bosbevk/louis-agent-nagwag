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
    /// Whether what the mount carries can't turn at all, on either axis: it has no motors. Ask this before
    /// <see cref="Allows"/>: a fixed mount may face home, and still refuses to be aimed there.
    /// </summary>
    public bool IsFixed => Pan.IsFixed && Tilt.IsFixed;

    /// <summary>
    /// Whether the head may face this aim: its pan inside the pan range and its tilt inside the tilt's. It tells where
    /// the head may face, not whether it can turn.
    /// </summary>
    public bool Allows(AimAngles aim) => Pan.Allows(aim.PanDegrees) && Tilt.Allows(aim.TiltDegrees);

    /// <summary>The range of this axis.</summary>
    public AngleRange For(AimAxis axis) => axis switch
    {
        AimAxis.Pan => Pan,
        AimAxis.Tilt => Tilt,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };
}
