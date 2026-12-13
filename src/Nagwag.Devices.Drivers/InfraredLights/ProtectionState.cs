using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Storage.Failures;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// What the lights' driver holds about its protection: the history last saved, the lockout and the fault that hold,
/// whether it qualified, whether its monitoring and the dark check's sight hold, whether the last reading kept measured
/// the current, whether the inhibit was asserted or the driver stopped, and the health they make.
/// </summary>
/// <remarks>
/// Not every change comes under the driver's turn: the watchdog marks monitoring lost and asserts the inhibit without
/// it, and the stop and a caller's inhibit come from outside. So each change and each check is made under one small
/// lock, and the watchdog and on can never both miss the other.
/// </remarks>
internal sealed class ProtectionState(HistoryStore store)
{
    private static readonly PartHealth NotQualified = Unavailable(PartReason.NoResponse);

    private readonly Lock _gate = new();
    private volatile PartHealth _health = NotQualified;
    private volatile bool _inhibited;
    private volatile bool _stopped;
    private ProtectionHistory? _history;
    private ProtectionCause? _lockout;
    private PartFailedException? _fault;
    private bool _qualified;
    private bool _monitoringLost;
    private bool _darkSightLost;
    private bool _currentUnmeasured;
    private bool _ambientHold;
    private bool _exposureOwed;
    private bool _savesStopped;

    /// <summary>The history as last read or saved.</summary>
    public ProtectionHistory? History
    {
        get
        {
            lock (_gate)
                return _history;
        }
    }

    /// <summary>Whether the lights may be on, as the history last saved says.</summary>
    public bool MayBeOn => History is { MayBeOn: true };

    /// <summary>Whether qualification finished in time.</summary>
    public bool Qualified
    {
        get
        {
            lock (_gate)
                return _qualified;
        }
    }

    /// <summary>The lights' health, as the driver holds it now.</summary>
    public PartHealth Health => _health;

    /// <summary>Whether heat holds the lights off: a latched trip, or the weather.</summary>
    public bool IsHeatHeld
    {
        get
        {
            lock (_gate)
                return _ambientHold || _history is { HeatLatched: true };
        }
    }

    /// <summary>Holds the lights off for the weather, in memory only; answers whether the hold is new.</summary>
    public bool HoldForAmbient()
    {
        lock (_gate)
        {
            var newlyHeld = !_ambientHold;
            _ambientHold = true;
            Publish();
            return newlyHeld;
        }
    }

    /// <summary>Lets the weather's hold go, once the board has cooled and held.</summary>
    public void ReleaseAmbient() => Change(() => _ambientHold = false);

    /// <summary>
    /// Takes up a recommissioned history: every lockout, fault and failed save forgotten, since the disk now holds a
    /// new generation the hardware check passed. The inhibit, once asserted, still holds.
    /// </summary>
    public void Recommissioned(ProtectionHistory renewed) =>
        Change(() =>
        {
            _history = renewed;
            _lockout = null;
            _fault = null;
            _savesStopped = false;
        });

    /// <summary>Holds the lights off while an exposure record is owed, and lets them go once it is kept.</summary>
    public void HoldForExposure(bool owed) => Change(() => _exposureOwed = owed);

    /// <summary>
    /// Saves a history that only adds a diagnosis, answering whether it held; a failure is never a lockout, and nothing
    /// is saved once a save protection needed has failed.
    /// </summary>
    public bool TrySaveDiagnostic(ProtectionHistory next)
    {
        if (_savesStopped)
            return false;

        try
        {
            store.Save(next);
            Trust(next);
            return true;
        }
        catch (Exception failure) when (IsDiskFailure(failure))
        {
            return false;
        }
    }

    /// <summary>Keeps the history a start may trust, or the one just saved.</summary>
    public void Trust(ProtectionHistory history) => Change(() => _history = history);

    /// <summary>Marks qualification finished in time.</summary>
    public void MarkQualified() => Change(() => _qualified = true);

    /// <summary>Marks the inhibit asserted, for good, so the lights show a lockout until a restart.</summary>
    public void MarkInhibited()
    {
        // The flag is set before the lock is taken, as on's check reads it, and then the health shows it.
        _inhibited = true;
        Change(() => { });
    }

    /// <summary>Marks the driver stopped, for good, so no new on is admitted and the lights show a lockout.</summary>
    public void MarkStopped()
    {
        _stopped = true;
        Change(() => { });
    }

    /// <summary>Keeps a fault the hardware reported as the lights' health.</summary>
    public void Keep(PartFailedException fault) => Change(() => _fault = fault);

    /// <summary>Holds the lights locked out for this cause, and notes it.</summary>
    public void LockOut(ProtectionCause cause, List<ProtectionNote> notes, Exception? failure = null)
    {
        Change(() => _lockout = cause);
        notes.Add(new ProtectionNote(cause, failure));
    }

    /// <summary>
    /// Marks monitoring lost, answering whether it was newly lost and whether the lights may be on at this moment.
    /// </summary>
    public bool LoseMonitoring(out bool mayBeOn)
    {
        lock (_gate)
        {
            mayBeOn = _history is { MayBeOn: true };
            var newlyLost = !_monitoringLost;
            _monitoringLost = true;
            Publish();
            return newlyLost;
        }
    }

    /// <summary>
    /// Marks monitoring back after a reading the driver keeps, unless the inhibit was asserted, which holds for good,
    /// and keeps whether that reading measured the current; answers whether the current is newly unmeasured.
    /// </summary>
    public bool MarkMonitored(bool currentMeasured)
    {
        lock (_gate)
        {
            var newlyUnmeasured = !currentMeasured && !_currentUnmeasured;
            _monitoringLost = _monitoringLost && _inhibited;
            _currentUnmeasured = !currentMeasured;
            Publish();
            return newlyUnmeasured;
        }
    }

    /// <summary>
    /// Marks the dark check's sight of the lights lost, answering whether it was newly lost; only a read-back that
    /// answers gives it back, whatever the pass reads.
    /// </summary>
    public bool LoseDarkSight()
    {
        lock (_gate)
        {
            var newlyLost = !_darkSightLost;
            _darkSightLost = true;
            Publish();
            return newlyLost;
        }
    }

    /// <summary>Gives the dark check its sight back, once a read-back has answered.</summary>
    public void RegainDarkSight() => Change(() => _darkSightLost = false);

    /// <summary>
    /// Saves a history that protects the lights, and keeps it. A save that fails locks the lights out at once, and no
    /// save is made after it, so nothing later can make the disk say less than it should.
    /// </summary>
    public bool SaveProtecting(ProtectionHistory next, List<ProtectionNote> notes)
    {
        if (_savesStopped)
            return false;

        try
        {
            store.Save(next);
            Trust(next);
            return true;
        }
        catch (Exception failure) when (IsDiskFailure(failure))
        {
            _savesStopped = true;
            LockOut(ProtectionCause.SaveFailed, notes, failure);
            return false;
        }
    }

    /// <summary>
    /// Throws, as a fault of the lights with the reason that holds them, unless on may go ahead: their health is ok,
    /// so qualified, monitored, the current measured, nothing locked out, faulted or held, and no inhibit.
    /// </summary>
    public void ThrowUnlessOnMayGoAhead()
    {
        lock (_gate)
        {
            if (_health.Condition != PartCondition.Ok)
                throw new PartFailedException(DevicePart.InfraredLights, _health.Reason!.Value);
            if (_inhibited || _stopped || _history is null)
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);
        }
    }

    /// <summary>
    /// Throws, as no response from the lights, unless a caller may read them, their output read back or their latest
    /// reading answered: qualified, and not stopped. A lockout, a fault or the inhibit refuses nothing here.
    /// </summary>
    public void ThrowUnlessReadMayGoAhead()
    {
        lock (_gate)
        {
            if (!_qualified || _stopped)
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        }
    }

    /// <summary>Makes one change under the lock, and works out the health again.</summary>
    private void Change(Action change)
    {
        lock (_gate)
        {
            change();
            Publish();
        }
    }

    /// <summary>Works out the lights' health from what is held, for the check to answer at once.</summary>
    private void Publish() =>
        _health = (_lockout, _fault, _qualified, _history, _ambientHold, _monitoringLost) switch
        {
            ({ }, _, _, _, _, _) => Unavailable(PartReason.ProtectionLockout),
            (_, { } fault, _, _, _, _) => Unavailable(fault.Reason),
            _ when _inhibited || _stopped => Unavailable(PartReason.ProtectionLockout),
            (_, _, false, _, _, _) => NotQualified,
            (_, _, _, { OverCurrentLatched: true }, _, _) => Unavailable(PartReason.OverCurrent),
            (_, _, _, { HeatLatched: true }, _, _) or (_, _, _, _, true, _) => Unavailable(PartReason.Overheated),
            (_, _, _, _, _, true) => Unavailable(PartReason.NoResponse),
            _ when _darkSightLost => Unavailable(PartReason.NoResponse),
            _ when _currentUnmeasured => Unavailable(PartReason.BadReadings),
            _ when _exposureOwed => Unavailable(PartReason.Overheated),
            _ => PartHealth.Ok(DevicePart.InfraredLights)
        };

    /// <summary>A failure of the disk under a save, which protection answers, not a mistake in the code.</summary>
    private static bool IsDiskFailure(Exception failure) =>
        failure is ReplaceFailedException or IOException or PlatformNotSupportedException;

    /// <summary>The lights unavailable, for this reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, reason);
}
