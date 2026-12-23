using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Makes the heartbeat's edges, and knows when the last one was. So it can say when the switch in the motors' supply
/// may have opened in between.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class SupplyProof(IHeartbeatLine heartbeat, HeadLimits limits, TimeProvider clock)
{
    private long? _lastEdgeAt;

    /// <summary>
    /// Whether an edge at this moment would come so long after the last one that the program may have stood still.
    /// </summary>
    public bool IsLate(long now) =>
        _lastEdgeAt is { } last && clock.GetElapsedTime(last, now) > limits.LongestEdgeGap;

    /// <summary>
    /// Makes one edge, and says no when it couldn't be made. Give it the moment just before it, the same one that was
    /// asked about.
    /// </summary>
    public bool TryMakeEdge(long now)
    {
        try
        {
            heartbeat.MakeEdge();
        }
        catch (Exception)
        {
            // It never came down the wire, so the last edge is still the one before it.
            return false;
        }

        // Not the time it is by now: the switch counts from the edge, so a pause inside the call is part of the gap.
        _lastEdgeAt = now;
        return true;
    }
}
