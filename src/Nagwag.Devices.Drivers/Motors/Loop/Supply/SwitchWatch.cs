using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors.Loop.Supply;

/// <summary>
/// Watches whether the switch in the motors' supply still does as the edges say: with them the power must come, and
/// without them it must go. The switch gets its own time for each.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class SwitchWatch(HeadLimits limits, TimeProvider clock)
{
    // The first edge since the power was last seen, or since the edges last had a break.
    private long? _edgesSince;

    // The first pass since the last edge. Each pass counts as one without, until it makes its edge.
    private long? _noEdgeSince;

    /// <summary>
    /// Takes one pass's look at the power, and gives what is wrong with the switch, or none. Say whether the program
    /// may have stood still since the last edge.
    /// </summary>
    public HeadFinding? Look(bool isOn, long now, bool mayHaveStoodStill)
    {
        var heldBackSince = _noEdgeSince;
        _noEdgeSince ??= now;

        // The switch may have opened by itself, so its time to close runs from the next edge.
        if (isOn || heldBackSince is not null || mayHaveStoodStill) _edgesSince = null;

        if (isOn) return HasLasted(heldBackSince, limits.SupplyOpenTime, now) ? HeadFinding.StartPowerStayedOn : null;
        return HasLasted(_edgesSince, limits.SupplyCloseTime, now) ? HeadFinding.StartPowerNeverCame : null;
    }

    /// <summary>Takes an edge that was made at this moment.</summary>
    public void KeepEdge(long now, bool mayHaveStoodStill)
    {
        if (mayHaveStoodStill) _edgesSince = null;

        _edgesSince ??= now;
        _noEdgeSince = null;
    }

    /// <summary>Whether this began, and at least so long ago.</summary>
    private bool HasLasted(long? since, TimeSpan time, long now) =>
        since is { } began && clock.GetElapsedTime(began, now) >= time;
}
