using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Faults;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Drivers.Presence.HeatSensor;

/// <summary>
/// Watches the heat sensor's line read by read, and holds a sighting for a while after the line falls, in the reading
/// alone. A line stuck high past its bound is a fault, which clears once a check has shown it and the line has read low
/// for the clearing hold, enough faults inside the window lock the sensor out until the service restarts, and a line
/// not read for its stale age gives no response.
/// </summary>
internal sealed class HeatSensorWatch(PresenceLimits limits, TimeProvider time)
{
    private readonly Lock _gate = new();
    private readonly FaultWindow _faults = new(limits.FaultWindow, limits.FaultsToLatch, time);

    // The line's own last level, never the held sighting: every fault, its clearing and the lockout are judged by it.
    private bool _high;
    private bool _readable;

    // Whether the last read failed, so the next failure belongs to the same spell; the start is not one.
    private bool _failing;
    private long _lastReadAt;
    private long? _lastHigh;
    private int _failedSpells;

    // When the line last showed that it isn't stuck, by a low that lasted, or was first read; a high past the bound
    // from then on is a fault.
    private long _notStuckAt;
    private long _lowSince;
    private bool _faulted;
    private bool _shown;
    private bool _latched;

    // Whether a low lasted since the last high, so that the next high is a new movement.
    private bool _hasRested;
    private long _movements;

    /// <summary>
    /// Whether the heat sensor says someone is there at that time: the line was last read high, or was read high within
    /// the sighting hold. It says nobody before the first read, and nothing of whether the sensor is healthy.
    /// </summary>
    public HeatReading Reading(long now)
    {
        lock (_gate)
            return new HeatReading(_high || IsHeld(now));
    }

    /// <summary>
    /// How many new movements the line has shown: each high that came after a low that lasted. A line that bounces
    /// makes none, and nor does one that is high from the first read.
    /// </summary>
    public long Movements
    {
        get
        {
            lock (_gate)
                return _movements;
        }
    }

    /// <summary>
    /// How many spells of failed reads the line has had, so one that was over before anybody asked can still be told.
    /// </summary>
    public int FailedSpells
    {
        get
        {
            lock (_gate)
                return _failedSpells;
        }
    }

    /// <summary>Takes one read of the line, and gives back what changed, for the driver to note after.</summary>
    public IReadOnlyList<PresenceCause> Observe(bool high, long at)
    {
        lock (_gate)
        {
            // A read right after a good one carries on what the watch knew of the line; the first read, or one after
            // a read that failed, starts it again, since the line may have done anything in the gap.
            var afterAGap = !_readable;
            var wasLow = _readable && !_high;
            _readable = true;
            _failing = false;
            _lastReadAt = at;
            _high = high;
            if (high) _lastHigh = at;

            if (_latched) return [];
            // Whatever its level, the first read after a gap is where the stuck time starts.
            if (afterAGap) _notStuckAt = at;
            return high ? TakeHigh(at) : TakeLow(at, wasLow);
        }
    }

    /// <summary>
    /// Takes a read of the line that failed, which is no fault but leaves the line unknown, and gives back the start
    /// of a spell of failed reads, once a spell.
    /// </summary>
    public IReadOnlyList<PresenceCause> ObserveUnreadable()
    {
        lock (_gate)
        {
            _readable = false;
            if (_failing) return [];

            _failing = true;
            _failedSpells++;
            return [PresenceCause.HeatSensorLineUnreadable];
        }
    }

    /// <summary>The health at that time, which a read may look at without it counting as shown.</summary>
    public PartHealth HealthAt(long now)
    {
        lock (_gate)
            return Current(now);
    }

    /// <summary>The health a check answers now, which also counts as the current fault having been shown.</summary>
    public PartHealth Report(long now)
    {
        lock (_gate)
        {
            // Only a stuck spell waits to be shown before it may clear; the others hold whatever is shown.
            var health = Current(now);
            if (health.Reason == PartReason.BadReadings) _shown = true;
            return health;
        }
    }

    /// <summary>Whether the last high read is younger than the sighting hold at that time.</summary>
    private bool IsHeld(long now) =>
        _lastHigh is { } seen && time.GetElapsedTime(seen, now) < limits.SightingHold;

    /// <summary>The health at that time.</summary>
    private PartHealth Current(long now)
    {
        if (_latched) return Unavailable(PartReason.ProtectionLockout);
        if (!_readable) return Unavailable(PartReason.NoResponse);

        // A read that never came back leaves the last good one to age, so a hung line is silence, never ok for ever.
        if (time.GetElapsedTime(_lastReadAt, now) >= limits.HeatLineStaleAge) return Unavailable(PartReason.NoResponse);
        return _faulted ? Unavailable(PartReason.BadReadings) : PartHealth.Ok(DevicePart.HeatSensor);
    }

    /// <summary>
    /// A read of the line high: a new movement after a low that lasted, and a fault once no low has lasted for longer
    /// than the bound.
    /// </summary>
    private IReadOnlyList<PresenceCause> TakeHigh(long at)
    {
        if (_hasRested) _movements++;
        _hasRested = false;
        if (_faulted || time.GetElapsedTime(_notStuckAt, at) <= limits.StuckHighBound) return [];

        // The fault's onset counts in the window, and the one that fills it is given as the lockout alone.
        _faults.Add(at);
        if (_faults.IsFull)
        {
            _latched = true;
            return [PresenceCause.HeatSensorLockedOut];
        }

        _faulted = true;
        return [PresenceCause.HeatSensorStuckHigh];
    }

    /// <summary>
    /// A read of the line low, which shows the line isn't stuck once the low has lasted, and clears a shown fault once
    /// it has gone on for the whole hold.
    /// </summary>
    private IReadOnlyList<PresenceCause> TakeLow(long at, bool wasLow)
    {
        if (!wasLow) _lowSince = at;

        // A loose wire touches low for a moment now and then, so only a low as long as a working sensor's counts.
        var lowFor = time.GetElapsedTime(_lowSince, at);
        if (lowFor >= limits.LastingLow) (_notStuckAt, _hasRested) = (at, true);
        if (!_faulted || !_shown || lowFor < limits.ClearingHold) return [];

        _faulted = false;
        _shown = false;
        return [PresenceCause.HeatSensorRecovered];
    }

    /// <summary>The heat sensor unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.HeatSensor, PartCondition.Unavailable, reason);
}
