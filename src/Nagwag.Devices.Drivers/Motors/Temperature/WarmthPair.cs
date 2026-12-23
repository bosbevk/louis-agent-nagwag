using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Motors.Temperature;

/// <summary>Why each motor may not be used for its warmth, or none for a motor that is cool.</summary>
internal sealed record WarmthPair(PartReason? Pan, PartReason? Tilt)
{
    /// <summary>Nobody knows yet how warm either is, and that is no better than a probe that can't be read.</summary>
    public static WarmthPair Unread { get; } = new(PartReason.NoResponse, PartReason.NoResponse);

    /// <summary>
    /// What stands against the head, or none while both are cool. A motor that is too warm comes before one that can't
    /// be read.
    /// </summary>
    public PartReason? First => Pan is PartReason.Overheated || Tilt is PartReason.Overheated
        ? PartReason.Overheated
        : Pan ?? Tilt;

    /// <summary>What stands against this axis's motor, or none while it is cool.</summary>
    public PartReason? ReasonOf(AimAxis axis) => axis is AimAxis.Pan ? Pan : Tilt;
}
