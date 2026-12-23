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
    private bool _nextFails;
    private Action? _before;
    private Action? _after;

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

    /// <summary>Makes the next edge fail, as a pin that can't be written does. The one after it works again.</summary>
    public void FailTheNextEdge()
    {
        lock (_gate)
            _nextFails = true;
    }

    /// <summary>
    /// Runs this inside each edge's call from now on, before the edge comes down the line, or nothing any more.
    /// </summary>
    public void RunBeforeEachEdge(Action? act)
    {
        lock (_gate)
            _before = act;
    }

    /// <summary>
    /// Runs this inside each edge's call from now on, once the edge came down the line, or nothing any more.
    /// </summary>
    public void RunAfterEachEdge(Action? act)
    {
        lock (_gate)
            _after = act;
    }

    /// <inheritdoc />
    public void MakeEdge()
    {
        // Neither act runs under the gate, so a test may still ask the switch anything while one is busy.
        ActBefore()?.Invoke();
        Count();
        ActAfter()?.Invoke();
    }

    /// <summary>What to run before the edge, or nothing.</summary>
    private Action? ActBefore()
    {
        lock (_gate)
            return _before;
    }

    /// <summary>What to run after the edge, or nothing.</summary>
    private Action? ActAfter()
    {
        lock (_gate)
            return _after;
    }

    /// <summary>Takes one edge at the time it is now, unless this one was to fail.</summary>
    private void Count()
    {
        lock (_gate)
        {
            if (_nextFails)
            {
                _nextFails = false;
                throw new IOException();
            }

            long now = clock.GetTimestamp();
            var gap = _edges > 0 ? clock.GetElapsedTime(_lastEdgeAt, now) : TimeSpan.Zero;
            if (gap > _longestGap) _longestGap = gap;

            _lastEdgeAt = now;
            _edges++;
        }
    }
}
