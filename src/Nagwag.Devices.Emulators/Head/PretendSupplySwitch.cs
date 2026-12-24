using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Emulators.Head;

/// <summary>
/// The pretend switch in the motors' supply, and the wire that senses their power: it closes at an edge on its
/// heartbeat line, and opens by itself once this long has gone by without another. Only a pretend motor that takes its
/// power from it feels that.
/// </summary>
/// <remarks>
/// Fowler's fake, at the heartbeat's port and the sense's, so the driver that will keep the real switch closed runs
/// over it unchanged.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSupplySwitch(TimeProvider clock, TimeSpan opensAfter, TimeSpan closesAfter = default)
    : IHeartbeatLine, ISupplySense
{
    private readonly Lock _gate = new();
    private readonly long _madeAt = clock.GetTimestamp();

    // Every time it gave the motors power, in order, so a motor can ask how long it had some since it last looked.
    private readonly List<Power> _powers = [];
    private int _edges;
    private TimeSpan _lastEdgeAt;
    private TimeSpan _longestGap;
    private bool _isStuck;
    private bool _nextFails;
    private bool _nextLookFails;
    private bool _nextLookIsWrong;
    private HungCall? _hungLook;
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
                return IsOnAt(Now);
        }
    }

    /// <summary>How long the motors have had their power without a break, or none while they have none.</summary>
    internal TimeSpan? PoweredFor
    {
        get
        {
            lock (_gate)
            {
                var now = Now;
                return IsOnAt(now) ? now - _powers[^1].From : null;
            }
        }
    }

    /// <summary>The time on its own clock, which began when it was made.</summary>
    private TimeSpan Now => clock.GetElapsedTime(_madeAt);

    /// <inheritdoc />
    public bool IsPowerOn()
    {
        // Taken, so it holds only one look, and never under the gate, so a test can still ask the switch anything.
        Interlocked.Exchange(ref _hungLook, null)?.Wait();

        lock (_gate)
        {
            if (_nextLookFails)
            {
                _nextLookFails = false;
                throw new IOException();
            }

            bool isWrong = _nextLookIsWrong;
            _nextLookIsWrong = false;
            return IsOnAt(Now) != isWrong;
        }
    }

    /// <summary>Opens it now and keeps it open, whatever edges come, until it is mended.</summary>
    public void StickOpen()
    {
        lock (_gate)
        {
            CutAt(Now);
            _isStuck = true;
        }
    }

    /// <summary>Closes it now and keeps it closed, with no edge at all, until it is mended.</summary>
    public void StickClosed()
    {
        lock (_gate)
        {
            KeepOn(Now, TimeSpan.MaxValue);
            _isStuck = true;
        }
    }

    /// <summary>Makes a stuck switch go by its edges again, and by the last one that came while it was stuck.</summary>
    public void Mend()
    {
        lock (_gate)
        {
            if (!_isStuck) return;

            var now = Now;
            var opensAt = _edges > 0 ? _lastEdgeAt + opensAfter : now;
            _isStuck = false;
            if (now < opensAt) KeepOn(now, opensAt);
            else CutAt(now);
        }
    }

    /// <summary>
    /// Makes the next look at the power fail, as a pin that can't be read does. The one after it works again.
    /// </summary>
    public void FailTheNextLook()
    {
        lock (_gate)
            _nextLookFails = true;
    }

    /// <summary>
    /// Makes the next look at the power say the opposite of what is true, as a loose wire may. The one after it is
    /// right again, and the motors keep the power they really have.
    /// </summary>
    public void MisreadTheNextLook()
    {
        lock (_gate)
            _nextLookIsWrong = true;
    }

    /// <summary>
    /// Makes the next look at the power hang until the test lets it go, and only then say whether it is on.
    /// </summary>
    public HungCall HangLook()
    {
        var hung = new HungCall();
        Volatile.Write(ref _hungLook, hung);

        return hung;
    }

    /// <summary>How long the motors had their power between these two moments of the clock.</summary>
    internal TimeSpan PoweredBetween(long from, long until)
    {
        var (first, last) = (clock.GetElapsedTime(_madeAt, from), clock.GetElapsedTime(_madeAt, until));
        lock (_gate)
            return _powers.Aggregate(TimeSpan.Zero, (sum, power) => sum + power.Within(first, last));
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

            var now = Now;
            var gap = _edges > 0 ? now - _lastEdgeAt : TimeSpan.Zero;
            if (gap > _longestGap) _longestGap = gap;

            _lastEdgeAt = now;
            _edges++;
            if (!_isStuck) Close(now);
        }
    }

    /// <summary>Closes it for this edge, under the gate, or keeps it closed if it still is.</summary>
    private void Close(TimeSpan now)
    {
        var opensAt = now + opensAfter;

        // One that is still closing goes on closing, so the power comes at the first edge's time.
        if (_powers is [.., var latest] && now < latest.Until) _powers[^1] = latest with { Until = opensAt };
        else _powers.Add(new Power(now + closesAfter, opensAt));
    }

    /// <summary>Whether the motors have their power at this moment, which is now, under the gate.</summary>
    private bool IsOnAt(TimeSpan now) => _powers is [.., var latest] && latest.From <= now && now < latest.Until;

    /// <summary>Gives the motors power from now until then, under the gate, with no break if they have it.</summary>
    private void KeepOn(TimeSpan now, TimeSpan until)
    {
        if (IsOnAt(now))
        {
            _powers[^1] = _powers[^1] with { Until = until };
            return;
        }

        CutAt(now);
        _powers.Add(new Power(now, until));
    }

    /// <summary>Takes the motors' power away now, under the gate, or calls off the closing it was at.</summary>
    private void CutAt(TimeSpan now)
    {
        if (_powers is [.., var latest] && now < latest.Until) _powers[^1] = latest with { Until = now };
    }

    /// <summary>One time the motors had power, by the switch's own clock. One that was called off is empty.</summary>
    private readonly record struct Power(TimeSpan From, TimeSpan Until)
    {
        /// <summary>How much of it lies between these two moments.</summary>
        public TimeSpan Within(TimeSpan first, TimeSpan last)
        {
            var from = From > first ? From : first;
            var until = Until < last ? Until : last;

            return until > from ? until - from : TimeSpan.Zero;
        }
    }
}
