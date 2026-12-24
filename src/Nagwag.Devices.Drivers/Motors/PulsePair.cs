using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// What both motors' pulses did at one moment. Ask for a fresh one after any call to a motor, since an old one still
/// says what was true before it.
/// </summary>
internal sealed record PulsePair(PulseState Pan, PulseState Tilt)
{
    /// <summary>Nobody can say of either.</summary>
    public static PulsePair Unknown { get; } = new(PulseState.Unknown, PulseState.Unknown);

    /// <summary>Whether both were read back as off.</summary>
    public bool AreBothOff => Pan is PulseState.Off && Tilt is PulseState.Off;

    /// <summary>Whether each is known, off or on, since its motor's last call came back well.</summary>
    public bool AreBothKnown => Pan is not PulseState.Unknown && Tilt is not PulseState.Unknown;

    /// <summary>Whether either motor has a pulse.</summary>
    public bool IsEitherDriving => Pan is PulseState.Driving || Tilt is PulseState.Driving;

    /// <summary>What this axis's pulse did.</summary>
    public PulseState StateOf(AimAxis axis) => axis is AimAxis.Pan ? Pan : Tilt;

    /// <summary>The same pair, with this axis's pulse now doing this.</summary>
    public PulsePair With(AimAxis axis, PulseState pulse) =>
        axis is AimAxis.Pan ? this with { Pan = pulse } : this with { Tilt = pulse };
}
