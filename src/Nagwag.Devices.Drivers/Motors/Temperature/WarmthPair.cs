using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors.Temperature;

/// <summary>Why each motor may not be used for its warmth, or none for a motor that is cool.</summary>
internal sealed record WarmthPair(PartReason? Pan, PartReason? Tilt)
{
    /// <summary>Nobody knows any more how warm either is.</summary>
    public static WarmthPair Unread { get; } = new(PartReason.NoResponse, PartReason.NoResponse);

    /// <summary>
    /// The first answer is still due. That stands against the head as much as a probe that can't be read, but nothing
    /// is wrong yet.
    /// </summary>
    public static WarmthPair Awaited { get; } = Unread with { IsAwaited = true };

    /// <summary>
    /// What stands against the head, or none while both are cool. A motor that is too warm comes before one that can't
    /// be read.
    /// </summary>
    public HeadFault? First => InOrder.FirstOrDefault();

    /// <summary>All that is wrong with the motors' warmth, in the same order.</summary>
    public IReadOnlyList<HeadFault> Faults => IsAwaited ? [] : InOrder;

    /// <summary>Whether no answer has come yet and none is late.</summary>
    private bool IsAwaited { get; init; }

    /// <summary>What stands against each motor, the pan's first where neither is worse.</summary>
    private HeadFault[] InOrder => (Pan, Tilt) switch
    {
        // With no answer for either it is the reading that failed, and neither motor's own probe.
        (PartReason.NoResponse, PartReason.NoResponse) => [new HeadFault(PartReason.NoResponse)],
        (not PartReason.Overheated, PartReason.Overheated) => [.. FaultsOf(AimAxis.Tilt), .. FaultsOf(AimAxis.Pan)],
        _ => [.. FaultsOf(AimAxis.Pan), .. FaultsOf(AimAxis.Tilt)]
    };

    /// <summary>What stands against this axis's motor, or none while it is cool.</summary>
    public PartReason? ReasonOf(AimAxis axis) => axis is AimAxis.Pan ? Pan : Tilt;

    /// <summary>What stands against this axis's motor, as a fault of its own.</summary>
    private HeadFault[] FaultsOf(AimAxis axis) => ReasonOf(axis) is { } reason ? [new HeadFault(reason, axis)] : [];
}
