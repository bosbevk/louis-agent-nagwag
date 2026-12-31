using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// What the camera's driver holds about its module: whether it qualified or stopped, the stills in flight, the failure
/// no still has cleared, when the camera was last in use and whether the sensor's time was last seen. How the module is
/// comes from the port with each question, so no good still can hide a loss just after it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraModuleState(TimeProvider clock)
{
    /// <summary>
    /// How long the camera rests after its last use before a trial may come, the same after every failure: provisional,
    /// until the bench measures it. Never under 10 seconds, since the sensor's kernel driver sets it up afresh only
    /// once it has been unused for 5.
    /// </summary>
    internal static readonly TimeSpan FailureHoldOff = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private readonly List<Task> _inFlight = [];
    private bool _qualified;

    // A start has tried its photo, whatever came of it, and none has proved the camera yet.
    private bool _owesItsProof;
    private bool _stopped;
    private bool _unreaped;
    private PartReason? _failure;

    // Why somebody else's program holds up every still, by the last look at it or still, or none.
    private PartReason? _inTheWay;
    private long _lastUsedAt;

    // When the last photo was over, whoever asked for it, or none before the first. A look at who is in the way begins
    // the rest above too, and is no photo.
    private long? _photoEndedAt;
    private bool _sensorTimeMissing;

    /// <summary>The module's health now, given how the camera stands.</summary>
    public PartHealth Health(CameraStanding now)
    {
        lock (_gate)
        {
            KeepThatItWontClose(now);
            return HeldHealth(now);
        }
    }

    /// <summary>
    /// Whether a trial still may be taken now, given how the camera stands: never while a slowed camera rests after a
    /// photo, and on a stopped one only as its cooling photo. The camera was in use as long as it couldn't be closed,
    /// and until a lost one's program was gone.
    /// </summary>
    public bool IsTrialDue(CameraStanding now)
    {
        lock (_gate)
        {
            KeepThatItWontClose(now);
            if (now.WontClose) return false;

            // Never before the watch over the heat has gone round once, however long a start hangs before that.
            // Somebody else's program is looked for whatever the heat says, since a look starts nothing.
            bool mayBegin = !_stopped && now.HasBeenWatched && (now.Allowed.MayProveItself || _inTheWay is not null);
            long restsSince = Math.Max(_lastUsedAt, now.Lost?.GoneAt ?? _lastUsedAt);
            return mayBegin && IsTrialOwed(now) && _inFlight.Count == 0 &&
                   clock.GetElapsedTime(restsSince) >= FailureHoldOff && LeftOfTheRest(now) <= TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Keeps what the look a trial begins with found, or a round of the watch over the camera: somebody else's program
    /// there, which is the failure a trial is to clear, or none any more.
    /// </summary>
    public void KeepLook(CaptureFailedException? found)
    {
        lock (_gate)
        {
            // A look that couldn't read the list says nothing of who is there, but the next one may wait too.
            if (found is null) _inTheWay = null;
            else RestAgain();

            if (found is { IsSomebodyElses: true }) _failure = _inTheWay = found.Reason;
        }
    }

    /// <summary>
    /// Refuses a capture or a scene read, with all that the module's health says, while it is unavailable, given how
    /// the camera stands. One that is only slowed does its job.
    /// </summary>
    public void ThrowIfDown(CameraStanding now)
    {
        lock (_gate)
        {
            KeepThatItWontClose(now);
            var health = HeldHealth(now);
            if (health is { Condition: PartCondition.Unavailable, Reason: { } reason })
                throw new PartFailedException(DevicePart.CameraModule, reason, beside: health.Beside);
        }
    }

    /// <summary>
    /// Counts a still in flight, or refuses it once the driver has stopped or while a slowed camera still rests, given
    /// how the camera stands.
    /// </summary>
    public void Enter(Task ended, CameraStanding now)
    {
        lock (_gate)
        {
            // A stopped module always has a reason, whether or not it can be closed or the port lost its camera.
            if (_stopped)
                throw new PartFailedException(DevicePart.CameraModule,
                    HeldHealth(CameraStanding.Clear).Reason!.Value);

            // Asked and counted in one step, so two who come at once are never both let in.
            ThrowIfTooSoon(now);
            _inFlight.Add(ended);
        }
    }

    /// <summary>
    /// Lets go of a still that has ended, however it ended, and starts the camera's rest, unless this refusal says that
    /// none was taken. While no still has proved the camera yet, a trial is owed from here on.
    /// </summary>
    public void Leave(Task ended, Exception? refusal)
    {
        lock (_gate)
        {
            // All under one lock, so no trial is ever due between a still's end and the rest after it.
            _inFlight.Remove(ended);

            // A busy camera was in use, by whoever it was busy with, but it took no photo for this caller.
            if (refusal is null or CameraBusyException) RestAgain();
            if (refusal is null) _photoEndedAt = clock.GetTimestamp();

            _owesItsProof = !_qualified;

            // Kept with the refusal itself, since the camera may be seen off before anybody asks how it is.
            if (refusal is PartFailedException { Reason: PartReason.CannotClose })
                (_failure, _lastUsedAt) = (PartReason.CannotClose, clock.GetTimestamp());
        }
    }

    /// <summary>
    /// Keeps that the camera was held open until now, so it rests as after any photo, whoever its pictures went to.
    /// </summary>
    public void KeepTheEndOfAHold()
    {
        lock (_gate)
        {
            RestAgain();
            _photoEndedAt = _lastUsedAt;
        }
    }

    /// <summary>
    /// The refusal of a photo whose open camera the heat has just closed, given how the camera stands: a slowed one is
    /// asked again once it has rested, as after any photo.
    /// </summary>
    public CameraHeldBackException RefuseAfterAClosing(CameraStanding now)
    {
        lock (_gate)
        {
            // Its caller may hear of the closing late, and is never told that nothing is left.
            var left = LeftOfTheRest(now);
            return CameraHeldBackException.CreateTooSoon(left > TimeSpan.Zero ? left : TimeSpan.FromTicks(1));
        }
    }

    /// <summary>
    /// Keeps a failed still's reason until a still comes back, and whether somebody else's program was why.
    /// </summary>
    public void KeepFailure(CaptureFailedException failed)
    {
        lock (_gate)
        {
            _failure = failed.Reason;
            _inTheWay = failed.IsSomebodyElses ? failed.Reason : null;
        }
    }

    /// <summary>
    /// Keeps a loss as the failure a trial is to clear, unless one is held already. Only for a trial, when no other
    /// still is under way that could clear it.
    /// </summary>
    public void KeepLoss(CameraLoss? lost)
    {
        lock (_gate)
            _failure ??= lost?.Failure.Reason;
    }

    /// <summary>
    /// Keeps a missed deadline as a failure until a still comes back, unless one is held already, whose reason says
    /// more.
    /// </summary>
    public void KeepTimeout()
    {
        // No rest starts here: the still's own end starts it, whenever that comes.
        lock (_gate)
            _failure ??= PartReason.NoResponse;
    }

    /// <summary>
    /// Keeps a still that came back, which proves the module there and then and lets captures in, and answers whether
    /// it cleared a failure.
    /// </summary>
    public bool KeepStill()
    {
        lock (_gate)
        {
            bool cleared = _failure is not null;
            (_failure, _inTheWay, _qualified) = (null, null, true);
            return cleared;
        }
    }

    /// <summary>
    /// Keeps that nobody watches the camera's heat, until the device starts again, and gives the refusal of this start,
    /// with this for the log. A camera that was stopped is refused for that.
    /// </summary>
    public PartFailedException RefuseUnwatched(string detail)
    {
        lock (_gate)
        {
            _failure ??= PartReason.HeatUnread;
            return new PartFailedException(DevicePart.CameraModule, HeldHealth(CameraStanding.Clear).Reason!.Value,
                detail);
        }
    }

    /// <summary>Holds the module down for a child the stop couldn't see gone.</summary>
    public void MarkUnreaped()
    {
        lock (_gate)
            _unreaped = true;
    }

    /// <summary>
    /// Marks the driver stopped, at the first stop only, and gives the end of every still then in flight.
    /// </summary>
    public Task? TakeTheStop()
    {
        lock (_gate)
        {
            if (_stopped)
                return null;
            _stopped = true;
            return Task.WhenAll(_inFlight);
        }
    }

    /// <summary>
    /// Keeps that the port gave no sensor time, and answers whether it is the first miss since one came.
    /// </summary>
    public bool TakeMissingSensorTime()
    {
        lock (_gate)
        {
            bool first = !_sensorTimeMissing;
            _sensorTimeMissing = true;
            return first;
        }
    }

    /// <summary>Keeps that the port gave a sensor time within the call.</summary>
    public void MarkSensorTimeSeen()
    {
        lock (_gate)
            _sensorTimeMissing = false;
    }

    /// <summary>Keeps now as the camera's last use, on the monotonic clock, under the gate.</summary>
    private void RestAgain() => _lastUsedAt = clock.GetTimestamp();

    /// <summary>Refuses a photo, under the gate, while a slowed camera takes another or rests after its last.</summary>
    private void ThrowIfTooSoon(CameraStanding now)
    {
        if (now.Allowed.RestBetweenPhotos == TimeSpan.Zero) return;

        // Nobody can tell yet when the one under way ends, so there are no seconds to say.
        if (_inFlight.Count > 0) throw new CameraBusyException();

        var left = LeftOfTheRest(now);
        if (left > TimeSpan.Zero) throw CameraHeldBackException.CreateTooSoon(left);
    }

    /// <summary>
    /// How long the camera must still rest before its next photo, on the monotonic clock, under the gate. It is nothing
    /// or less once that is over, and for a camera that isn't slowed.
    /// </summary>
    private TimeSpan LeftOfTheRest(CameraStanding now)
    {
        // An open camera that the heat closed was in use until then, whoever its last picture went to.
        long? restsSince = new[] { _photoEndedAt, now.ClosedForHeatAt }.Max();
        return restsSince is { } since
            ? now.Allowed.RestBetweenPhotos - clock.GetElapsedTime(since)
            : TimeSpan.Zero;
    }

    /// <summary>
    /// Keeps, under the gate, that the camera couldn't be closed as the failure a trial is to clear, so its going off
    /// alone never makes it well. It was in use until now, so its rest starts again too.
    /// </summary>
    private void KeepThatItWontClose(CameraStanding now)
    {
        if (!now.WontClose) return;

        _failure = PartReason.CannotClose;
        RestAgain();
    }

    /// <summary>
    /// Whether anything stands for a trial to clear, under the gate, a stop over its heat too. A start that didn't
    /// prove the camera owes one until a photo has, whatever kept it from that.
    /// </summary>
    private bool IsTrialOwed(CameraStanding now) =>
        _owesItsProof || _failure is not null || now.Lost is not null || now.Allowed.IsCoolingPhotoDue;

    /// <summary>
    /// The module's health from what is held, under the gate: a camera that can't be closed or whose child the stop
    /// couldn't see gone, somebody else's program, the stop, a heat that allows no still, a failure no still has
    /// cleared, however long ago, an open camera that was lost, no qualification yet, and a heat that only slows it, in
    /// that order.
    /// </summary>
    private PartHealth HeldHealth(CameraStanding now) =>
        (now.WontClose || _unreaped ? PartReason.CannotClose : _inTheWay, _stopped, now.Allowed.MayTakeStills,
            _failure ?? now.Lost?.Failure.Reason, _qualified) switch
        {
            ({ } held, _, _, _, _) => ModuleDown(held),
            (_, true, _, _, _) => ModuleDown(PartReason.ProtectionLockout),
            (_, _, false, _, _) => now.Allowed.Health,
            (_, _, _, { } failure, _) => ModuleDown(failure),
            (_, _, _, null, false) => ModuleDown(PartReason.NoResponse),
            _ => now.Allowed.Health
        };

    /// <summary>The module unavailable, for this reason.</summary>
    private static PartHealth ModuleDown(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);
}
