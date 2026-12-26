using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// Every cause for which nobody knows where the head stands, and when somebody last looked. It has no lock of its own,
/// so whoever holds it guards it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class PositionLosses(HeadLimits limits, TimeProvider clock)
{
    // Each cause once: the first, and any later one of another motor.
    private readonly List<HeadFault> _losses = [];

    private long? _lastPassAt;

    /// <summary>Every cause there is now, a loop that stood still too long among them, or none.</summary>
    public IReadOnlyList<HeadFault> All =>
        _losses.Count == 0 && HasStoodStill ? [new HeadFault(PartReason.PositionLost)] : _losses;

    /// <summary>
    /// Whether the loop has read no angles for longer than the switch takes to open. Before its first pass there is
    /// nothing to judge.
    /// </summary>
    public bool HasStoodStill =>
        _lastPassAt is { } lastPassAt && clock.GetElapsedTime(lastPassAt) > limits.SupplyOpenTime;

    /// <summary>
    /// Keeps that nobody knows where the head stands. Name each axis whose angle is to blame, or none when no angle is.
    /// </summary>
    public void Keep(params AimAxis[] atFault)
    {
        var added = atFault.Select(axis => new HeadFault(PartReason.PositionLost, axis)).Except(_losses).ToArray();

        // Two at once is neither motor's own fault, and neither is a loss with no angle to blame.
        if (added is [var one]) _losses.Add(one);
        else if (_losses.Count == 0) _losses.Add(new HeadFault(PartReason.PositionLost));
    }

    /// <summary>Forgets every cause, once the head stands steady.</summary>
    public void Clear() => _losses.Clear();

    /// <summary>Keeps that the loop has just read both angles.</summary>
    public void FinishReads()
    {
        // The motors had no power while the loop stood still, so a pass alone doesn't say where the head is.
        if (HasStoodStill) Keep();
        _lastPassAt = clock.GetTimestamp();
    }
}
