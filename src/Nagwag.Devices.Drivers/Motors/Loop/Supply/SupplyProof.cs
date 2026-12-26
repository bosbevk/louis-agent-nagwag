using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors.Loop.Supply;

/// <summary>
/// Makes the heartbeat's edges and looks at whether the motors have their power. At a start it proves that the switch
/// in their supply closes, opens and closes again. From then on it says which of the wires' readings count, and whether
/// the power is gone or the switch fails.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class SupplyProof(
    IHeartbeatLine heartbeat,
    ISupplySense sense,
    HeadLimits limits,
    TimeProvider clock)
{
    private readonly SwitchWatch _watch = new(limits, clock);
    private volatile StartCheck _check = new(null, null);
    private Stage _stage = Stage.Closing;
    private long? _stagesFirstEdgeAt;
    private long? _lastEdgeAt;
    private long? _poweredSince;

    // How long after the last edge the check first saw the power gone, while no look since has seen it again.
    private TimeSpan? _goneAfter;

    /// <summary>
    /// What the start's check has found so far, or a later look when that found the first fault. Any thread may ask.
    /// </summary>
    public StartCheck Check => _check;

    /// <summary>Whether the switch has passed its check at this start, whatever it did since.</summary>
    public bool HasPassed => _stage is Stage.Passed;

    /// <summary>Whether the pass must make no edge, since the switch is being watched to open.</summary>
    public bool HoldsEdgesBack => _stage is Stage.Opening;

    /// <summary>
    /// Whether this pass saw the motors without power, though the switch had passed its check. A wire that couldn't be
    /// read doesn't say so.
    /// </summary>
    public bool IsPowerGone { get; private set; }

    /// <summary>
    /// Whether an angle read in this pass says where the head stands: the switch has passed its check, and the motors
    /// have had their power long enough.
    /// </summary>
    public bool DoReadingsCount { get; private set; }

    /// <summary>Whether this is the first pass whose readings count, at a start or after the power was gone.</summary>
    public bool IsFirstToCount { get; private set; }

    /// <summary>
    /// Whether an edge at this moment would come so long after the last one that the program may have stood still.
    /// </summary>
    public bool IsLate(long now) =>
        _lastEdgeAt is { } last && clock.GetElapsedTime(last, now) > limits.LongestEdgeGap;

    /// <summary>
    /// Looks once at the motors' power, which each pass does before anything else, and takes the start's check a step
    /// further, or watches the switch once that is over. It says no when that finds a fault.
    /// </summary>
    public bool TryLook(long now)
    {
        bool? isOn = ReadPower();
        _poweredSince = isOn is true ? _poweredSince ?? now : null;

        var fault = isOn is { } known ? TakeFurther(known, now) : HeadFinding.StartSupplyLineFailed;
        if (fault is { } found) Fail(found);
        IsPowerGone = isOn is false && _stage is Stage.Passed;

        // Counted from when the power was first seen again, since the wires need a while to say anything true.
        bool doCount = _stage is Stage.Passed && _poweredSince is { } since &&
                       clock.GetElapsedTime(since, now) >= limits.SupplySettleTime;
        IsFirstToCount = doCount && !DoReadingsCount;
        DoReadingsCount = doCount;

        return fault is null;
    }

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
            Fail(HeadFinding.StartSupplyLineFailed);
            return false;
        }

        // Not the time it is by now: the switch counts from the edge, so a pause inside the call is part of the gap.
        _watch.KeepEdge(now, IsLate(now));
        _lastEdgeAt = now;
        _stagesFirstEdgeAt ??= now;
        return true;
    }

    /// <summary>Whether the motors have their power now, or none when the wire can't be read.</summary>
    private bool? ReadPower()
    {
        try
        {
            return sense.IsPowerOn();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Takes the check one look further, and gives what it finds wrong, or none.</summary>
    private HeadFinding? TakeFurther(bool isOn, long now)
    {
        // In every pass, so it knows of the power and the edges already when the start's check is over.
        var watched = _watch.Look(isOn, now, IsLate(now));

        return _stage switch
        {
            Stage.Closing => WaitForPower(isOn, Stage.Opening, now),
            Stage.Opening => WaitForTheCut(isOn, now),
            Stage.Returning => WaitForPower(isOn, Stage.Passed, now),
            Stage.Passed => watched,
            _ => null
        };
    }

    /// <summary>
    /// Goes on to this stage once the power is there. It has the switch's own time to come, from the stage's first
    /// edge.
    /// </summary>
    private HeadFinding? WaitForPower(bool isOn, Stage next, long now)
    {
        // Power from before the first edge is the last program's, and proves nothing of this one's edges.
        if (_stagesFirstEdgeAt is not { } firstEdgeAt) return null;

        if (!isOn)
            return clock.GetElapsedTime(firstEdgeAt, now) >= limits.SupplyCloseTime
                ? HeadFinding.StartPowerNeverCame
                : null;

        _stage = next;
        return null;
    }

    /// <summary>
    /// Lets the edges go on once the power is surely gone. It must go in the switch's own time to open, and no sooner
    /// than a good one lets it.
    /// </summary>
    private HeadFinding? WaitForTheCut(bool isOn, long now)
    {
        // This stage is only reached after an edge, and none has been made since.
        if (_lastEdgeAt is not { } lastEdgeAt) return null;

        var sinceTheEdge = clock.GetElapsedTime(lastEdgeAt, now);
        if (isOn)
        {
            // Power that is there again was never cut, so the look that missed it proves nothing.
            _goneAfter = null;
            return sinceTheEdge >= limits.SupplyOpenTime ? HeadFinding.StartPowerStayedOn : null;
        }

        // One look may be wrong, so the next one must see it too. This time is taken after the look, since the power
        // may have gone while a slow one lasted.
        if (_goneAfter is not { } openedAfter)
        {
            _goneAfter = clock.GetElapsedTime(lastEdgeAt);
            return null;
        }

        _check = _check with { OpenedAfter = openedAfter };

        // This time can read too long and never too short, so a slow look refuses no good switch.
        if (openedAfter < limits.ShortestSwitchHold) return HeadFinding.StartPowerWentTooSoon;

        _stagesFirstEdgeAt = null;
        _stage = Stage.Returning;
        return null;
    }

    /// <summary>Keeps the first fault found, and ends a check that hasn't passed yet.</summary>
    private void Fail(HeadFinding fault)
    {
        _check = _check with { Fault = _check.Fault ?? fault };
        if (_stage is not Stage.Passed) _stage = Stage.Failed;
    }

    /// <summary>
    /// What the start's check found: the first fault of the switch or its wires, and how long the switch took to open
    /// after the last edge. Each is none until it is known.
    /// </summary>
    internal sealed record StartCheck(HeadFinding? Fault, TimeSpan? OpenedAfter);

    /// <summary>How far the start's check has come.</summary>
    private enum Stage
    {
        /// <summary>Edges are made, and the power should come.</summary>
        Closing,

        /// <summary>No edge is made, and the power should go.</summary>
        Opening,

        /// <summary>Edges are made again, and the power should come back.</summary>
        Returning,

        /// <summary>The switch did all three, and is watched from here on.</summary>
        Passed,

        /// <summary>The switch didn't, or one of its wires threw.</summary>
        Failed
    }
}
