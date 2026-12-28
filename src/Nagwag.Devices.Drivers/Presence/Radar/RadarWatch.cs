using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Drivers.Presence.Radar;

/// <summary>
/// Watches the radar by its frames and its line: gone quiet, garbled, busy with its noise detection, at odds with its
/// line or its line lost is a fault, which holds until a check has shown it and enough good frames in a row have come;
/// its line alone never makes it ok, and a lost link only starts that count again.
/// </summary>
internal sealed class RadarWatch(PresenceLimits limits, TimeProvider time)
{
    private readonly Lock _gate = new();
    private RadarReport? _lastGood;
    private long _lastGoodAt;
    private bool _noiseIsNewest;
    private int _refusedRun;
    private long? _lastRefusedAt;
    private bool? _out;
    private long? _unreadableSince;

    // When the read of the line that is under way began, or none between two reads.
    private long? _outAskedAt;
    private long? _disagreeingSince;
    private int _goodRun;

    // The radar starts unheard, so it needs the same run of good frames to come up as to recover from a fault.
    private PresenceCause? _fault = PresenceCause.RadarSilent;

    // The fault a check last showed. The start's silence is never noted as a fault, so no check need show it.
    private PresenceCause? _shownFault = PresenceCause.RadarSilent;

    /// <summary>Takes one frame that passed every check, and gives back what changed, for the driver to note.</summary>
    public IReadOnlyList<PresenceCause> ObserveFrame(RadarReport report, long at)
    {
        lock (_gate)
        {
            // What the time alone changed is settled first, so a frame after a silence notes the silence.
            var changes = new List<PresenceCause>();
            Settle(at, changes);

            // Time with no fresh frame counts toward no bound, so a disagreement from before a silence starts again.
            if (!IsFresh(at)) _disagreeingSince = null;

            _noiseIsNewest = !report.IsOk;
            if (report.IsOk)
            {
                _lastGood = report;
                _lastGoodAt = at;
                _refusedRun = 0;
            }

            UpdateAgreement(at);
            Settle(at, changes);
            if (report.IsOk) CountTowardRecovery(at, changes);
            return changes;
        }
    }

    /// <summary>Takes the frames refused since the last call, and gives back what changed.</summary>
    public IReadOnlyList<PresenceCause> ObserveRefused(int count, long at)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        lock (_gate)
        {
            var changes = new List<PresenceCause>();
            Settle(at, changes);
            if (count == 0) return changes;

            // A refusal breaks the run of good frames a recovery counts.
            _refusedRun += count;
            _lastRefusedAt = at;
            _goodRun = 0;
            Settle(at, changes);
            return changes;
        }
    }

    /// <summary>
    /// Takes that a read of the radar's line begins. One that never ends is a lost line once it has lasted the bound.
    /// </summary>
    public void BeginOutRead(long at)
    {
        lock (_gate)
            _outAskedAt ??= at;
    }

    /// <summary>Takes one read of the radar's line, and gives back what changed.</summary>
    public IReadOnlyList<PresenceCause> ObserveOut(bool high, long at) => TakeOut(high, at);

    /// <summary>
    /// Takes a read of the radar's line that failed, which leaves the line unknown: no sighting, and no fault until
    /// such reads have lasted the bound, but a disagreement already running is still judged and a line fault held.
    /// Gives back what changed, the start of a spell of failed reads among it, once a spell.
    /// </summary>
    public IReadOnlyList<PresenceCause> ObserveOutUnreadable(long at) => TakeOut(null, at);

    /// <summary>
    /// Takes the loss of the radar's serial link, and gives back what changed, the loss itself included; how old its
    /// last good frame grows, not the loss, decides whether it is quiet.
    /// </summary>
    public IReadOnlyList<PresenceCause> ObserveLinkLost(long at)
    {
        lock (_gate)
        {
            var changes = new List<PresenceCause>();
            Settle(at, changes);

            // Frames from before the loss and after it are not one unbroken run.
            _goodRun = 0;
            changes.Add(PresenceCause.RadarLinkLost);
            return changes;
        }
    }

    /// <summary>
    /// The health a check answers now, the fault the time alone brought included; a fault it answers has been shown.
    /// </summary>
    public PartHealth Report(long now)
    {
        lock (_gate)
        {
            var fault = FaultAt(now) ?? _fault;
            if (fault is not null) _shownFault = fault;
            return HealthOf(fault);
        }
    }

    /// <summary>The health at that time, which a read may look at without it counting as shown.</summary>
    public PartHealth HealthAt(long now)
    {
        lock (_gate)
            return HealthOf(FaultAt(now) ?? _fault);
    }

    /// <summary>Whether the radar says someone is there now, by its fresh last good frame or by its line.</summary>
    public RadarReading Reading(long now)
    {
        lock (_gate)
        {
            if (IsFresh(now) && _lastGood is { SeesSomeone: true } frame) return new(true, frame.DetectionMetres);

            // Only the line says someone, so no frame measured how far.
            return _out == true ? new(true, null) : new(false, 0);
        }
    }

    /// <summary>The fault the radar shows at that time, if any, from what it was last told.</summary>
    private PresenceCause? FaultAt(long at)
    {
        if (_noiseIsNewest) return PresenceCause.RadarNoiseDetection;
        if (_refusedRun >= limits.RefusedRunToFault) return PresenceCause.RadarFramesRefused;

        // Not one good frame yet is silence, whatever was refused, since a reader joining the stream mid-frame
        // refuses what it joined.
        if (_lastGood is null) return PresenceCause.RadarSilent;
        if (!IsFresh(at)) return WasRefusedWithin(at) ? PresenceCause.RadarFramesRefused : PresenceCause.RadarSilent;

        // A running disagreement is judged whether or not the line still reads, so a line that fails can't hide it. It
        // comes before the lost line: a line whose reads fail starts none, so with both past the bound it began first.
        if (IsPastTheBound(_disagreeingSince, at)) return PresenceCause.RadarCrossCheckFailed;

        // Without its line the radar's frames are half its word, so their nobody can't be trusted for ever. A read that
        // never comes back tells no more than one that fails.
        return IsPastTheBound(_unreadableSince ?? _outAskedAt, at) ? PresenceCause.RadarLineLost : null;
    }

    /// <summary>Whether what began then, if anything did, has lasted longer than the cross-check bound.</summary>
    private bool IsPastTheBound(long? since, long at) =>
        since is { } began && time.GetElapsedTime(began, at) > limits.CrossCheckBound;

    /// <summary>Takes the line's level at that time, none if it can't be read, and gives back what changed.</summary>
    private IReadOnlyList<PresenceCause> TakeOut(bool? level, long at)
    {
        lock (_gate)
        {
            var changes = new List<PresenceCause>();

            // What the time alone changed is settled before the new level is taken, as a frame's is.
            Settle(at, changes);
            _outAskedAt = null;

            // A failed read after the start or a good read begins a spell, noted once, not at every failed read.
            if (level is null && _unreadableSince is null) changes.Add(PresenceCause.RadarLineUnreadable);
            _unreadableSince = level is null ? _unreadableSince ?? at : null;
            _out = level;

            // A line fault clears only on frames that agree with a line that read, so a failed read between two
            // frames starts their count again.
            if (IsLineFaultUnchecked) _goodRun = 0;
            UpdateAgreement(at);
            Settle(at, changes);
            return changes;
        }
    }

    /// <summary>Holds the fault the radar shows at that time, noting a new one, and restarts the recovery.</summary>
    private void Settle(long at, List<PresenceCause> changes)
    {
        if (FaultAt(at) is not { } fault) return;

        _goodRun = 0;
        if (fault == _fault) return;

        _fault = fault;
        changes.Add(fault);
    }

    /// <summary>
    /// Counts a good frame toward clearing the held fault, if it agrees with the line; the fault clears only once a
    /// check has shown it too.
    /// </summary>
    private void CountTowardRecovery(long at, List<PresenceCause> changes)
    {
        if (_fault is null || FaultAt(at) is not null) return;

        // A frame at odds with the line, or one it can't check while the fault is the line's own, proves nothing.
        if (_disagreeingSince is not null || IsLineFaultUnchecked)
        {
            _goodRun = 0;
            return;
        }

        _goodRun++;
        if (_goodRun < limits.GoodFramesToRecover || _shownFault != _fault) return;

        _fault = null;
        _shownFault = null;
        _goodRun = 0;
        changes.Add(PresenceCause.RadarRecovered);
    }

    /// <summary>
    /// Starts or ends the line's disagreement with a fresh frame; only a line that read and agrees ends one, and with
    /// no fresh frame none runs.
    /// </summary>
    private void UpdateAgreement(long at)
    {
        // A failed read leaves a running disagreement's start where it was, so failures can never hide one.
        if (_out is null && IsFresh(at)) return;

        if (IsFresh(at) && _out is { } high && _lastGood is { } frame && frame.SeesSomeone != high)
            _disagreeingSince ??= at;
        else
            _disagreeingSince = null;
    }

    /// <summary>Whether the fault held is the line's own, at odds or lost, and the line can't be read now.</summary>
    private bool IsLineFaultUnchecked =>
        _fault is PresenceCause.RadarCrossCheckFailed or PresenceCause.RadarLineLost && _out is null;

    /// <summary>Whether the last good frame is younger than the stale age at that time.</summary>
    private bool IsFresh(long at) => _lastGood is not null && time.GetElapsedTime(_lastGoodAt, at) < limits.StaleAge;

    /// <summary>Whether a frame was refused within the stale age before that time.</summary>
    private bool WasRefusedWithin(long at) =>
        _lastRefusedAt is { } refused && time.GetElapsedTime(refused, at) < limits.StaleAge;

    /// <summary>The radar's health with this fault, ok with none.</summary>
    private static PartHealth HealthOf(PresenceCause? fault) => fault is { } held
        ? new PartHealth(DevicePart.Radar, PartCondition.Unavailable, ReasonFor(held))
        : PartHealth.Ok(DevicePart.Radar);

    /// <summary>The reason the radar's health gives for a fault.</summary>
    private static PartReason ReasonFor(PresenceCause fault) => fault switch
    {
        PresenceCause.RadarSilent or PresenceCause.RadarLineLost => PartReason.NoResponse,
        PresenceCause.RadarNoiseDetection => PartReason.HardwareFault,
        PresenceCause.RadarFramesRefused or PresenceCause.RadarCrossCheckFailed => PartReason.BadReadings,
        _ => throw new ArgumentOutOfRangeException(nameof(fault))
    };
}
