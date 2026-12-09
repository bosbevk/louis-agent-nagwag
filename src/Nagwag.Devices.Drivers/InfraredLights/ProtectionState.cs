using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Storage.Failures;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// What the lights' driver holds about its protection: the history last saved, the lockout and the fault that hold,
/// whether it qualified and whether the inhibit was asserted, and the health all of that comes to.
/// </summary>
/// <remarks>
/// Only the driver's turn changes it, one change at a time; the health and the inhibit are read and set without the
/// turn, so a health check and an emergency off never wait.
/// </remarks>
internal sealed class ProtectionState(HistoryStore store)
{
    private static readonly PartHealth NotQualified = Unavailable(PartReason.NoResponse);

    private volatile PartHealth _health = NotQualified;
    private volatile bool _inhibited;
    private bool _savesStopped;

    /// <summary>The history as last read or saved.</summary>
    public ProtectionHistory? History { get; private set; }

    /// <summary>The lockout that holds, if any.</summary>
    public ProtectionCause? Lockout { get; private set; }

    /// <summary>A fault the hardware reported, if any.</summary>
    public PartFailedException? Fault { get; private set; }

    /// <summary>Whether qualification finished in time.</summary>
    public bool Qualified { get; private set; }

    /// <summary>Whether the inhibit was asserted; once it is, it never lets go.</summary>
    public bool Inhibited => _inhibited;

    /// <summary>The lights' health, as the driver holds it now.</summary>
    public PartHealth Health => _health;

    /// <summary>Keeps the history a start may trust.</summary>
    public void Trust(ProtectionHistory history) => History = history;

    /// <summary>Marks qualification finished in time.</summary>
    public void MarkQualified()
    {
        Qualified = true;
        Publish();
    }

    /// <summary>Marks the inhibit asserted, for good.</summary>
    public void MarkInhibited() => _inhibited = true;

    /// <summary>Keeps a fault the hardware reported as the lights' health.</summary>
    public void Keep(PartFailedException fault)
    {
        Fault = fault;
        Publish();
    }

    /// <summary>Holds the lights locked out for this cause, and notes it.</summary>
    public void LockOut(ProtectionCause cause, List<ProtectionNote> notes, Exception? failure = null)
    {
        Lockout = cause;
        notes.Add(new ProtectionNote(cause, failure));
        Publish();
    }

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
            History = next;
            return true;
        }
        catch (Exception failure) when (
            failure is ReplaceFailedException or IOException or PlatformNotSupportedException)
        {
            _savesStopped = true;
            LockOut(ProtectionCause.SaveFailed, notes, failure);
            return false;
        }
    }

    /// <summary>
    /// Throws, as a fault of the lights with the reason that holds them, unless on may go ahead: qualified, not locked
    /// out, no fault, and no inhibit.
    /// </summary>
    public void ThrowUnlessOnMayGoAhead()
    {
        if (_health.Condition != PartCondition.Ok)
            throw new PartFailedException(DevicePart.InfraredLights, _health.Reason!.Value);
        if (_inhibited || History is null)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);
    }

    /// <summary>Works out the lights' health from what is held, for the check to answer at once.</summary>
    private void Publish() =>
        _health = (Lockout, Fault, Qualified) switch
        {
            ({ }, _, _) => Unavailable(PartReason.ProtectionLockout),
            (_, { } fault, _) => Unavailable(fault.Reason),
            (_, _, false) => NotQualified,
            _ => PartHealth.Ok(DevicePart.InfraredLights)
        };

    /// <summary>The lights unavailable, for this reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, reason);
}
