using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Emulators.Head;

/// <summary>
/// The pretend switch in the motors' supply: it closes at an edge on its heartbeat line, and opens by itself once this
/// long has gone by without another. It only says so, and takes no power from the pretend motors.
/// </summary>
/// <remarks>
/// Fowler's fake, at the heartbeat's port, so the driver that will keep the real switch closed runs over it unchanged.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSupplySwitch(TimeProvider clock, TimeSpan opensAfter) : IHeartbeatLine
{
    private readonly Lock _gate = new();
    private int _edges;
    private long _lastEdgeAt;
    private TimeSpan _longestGap;

    /// <summary>How many edges came down its line.</summary>
    public int Edges
    {
        get
        {
            lock (_gate)
                return _edges;
        }
    }

    /// <summary>The longest time between two edges that came one after the other, and zero before the second.</summary>
    public TimeSpan LongestGap
    {
        get
        {
            lock (_gate)
                return _longestGap;
        }
    }

    /// <summary>Whether it lets the motors have their power now. It is open until its first edge.</summary>
    public bool IsClosed
    {
        get
        {
            lock (_gate)
                return _edges > 0 && clock.GetElapsedTime(_lastEdgeAt) < opensAfter;
        }
    }

    /// <inheritdoc />
    public void MakeEdge()
    {
        lock (_gate)
        {
            long now = clock.GetTimestamp();
            var gap = _edges > 0 ? clock.GetElapsedTime(_lastEdgeAt, now) : TimeSpan.Zero;
            if (gap > _longestGap) _longestGap = gap;

            _lastEdgeAt = now;
            _edges++;
        }
    }
}
