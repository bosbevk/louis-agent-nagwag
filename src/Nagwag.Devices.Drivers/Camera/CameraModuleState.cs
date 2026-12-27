using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// What the camera's driver holds about its module: whether it qualified or stopped, the stills in flight, the failure
/// no still has cleared, when the camera was last in use, whether the sensor's time was last seen and the loss last
/// noted. How the module is comes from the port with each question, so no good still can hide a loss just after it.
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
    private bool _stopped;
    private bool _unreaped;
    private PartReason? _failure;
    private long _lastUsedAt;
    private bool _sensorTimeMissing;
    private CameraLoss? _notedLoss;

    /// <summary>
    /// The module's health now, given whether the port still holds a child it couldn't end, what open camera it lost
    /// and what the heat allows.
    /// </summary>
    public PartHealth Health(bool childHeld, CameraLoss? lost, HeatAllowance allowed)
    {
        lock (_gate)
            return HeldHealth(childHeld, lost, allowed);
    }

    /// <summary>
    /// Whether a trial still may be taken now, given the same three, so never while the heat allows no still. The
    /// camera was in use as long as the port held a child, and until a lost one's program was gone.
    /// </summary>
    public bool IsTrialDue(bool childHeld, CameraLoss? lost, HeatAllowance allowed)
    {
        lock (_gate)
        {
            if (childHeld)
            {
                RestAgain();
                return false;
            }

            bool owed = _qualified && !_stopped && allowed.MayTakeStills &&
                        (_failure is not null || lost is not null);
            long restsSince = Math.Max(_lastUsedAt, lost?.GoneAt ?? _lastUsedAt);
            return owed && _inFlight.Count == 0 && clock.GetElapsedTime(restsSince) >= FailureHoldOff;
        }
    }

    /// <summary>
    /// Refuses a capture or a scene read, for the module's reason, while it is unavailable, given the same three. One
    /// that is only slowed does its job.
    /// </summary>
    public void ThrowIfDown(bool childHeld, CameraLoss? lost, HeatAllowance allowed)
    {
        lock (_gate)
        {
            var health = HeldHealth(childHeld, lost, allowed);
            if (health is { Condition: PartCondition.Unavailable, Reason: { } reason })
                throw new PartFailedException(DevicePart.CameraModule, reason);
        }
    }

    /// <summary>Counts a still in flight, or refuses it once the driver has stopped.</summary>
    public void Enter(Task ended)
    {
        lock (_gate)
        {
            // A stopped module always has a reason, whether or not the port holds a child or lost its camera.
            if (_stopped)
                throw new PartFailedException(DevicePart.CameraModule,
                    HeldHealth(childHeld: false, lost: null, HeatAllowance.Everything).Reason!.Value);
            _inFlight.Add(ended);
        }
    }

    /// <summary>
    /// Lets go of a still that has ended, however it ended, and starts the camera's rest, unless the heat refused it.
    /// </summary>
    public void Leave(Task ended, bool wasRefused)
    {
        lock (_gate)
        {
            // Both under one lock, so no trial is ever due between a still's end and the rest after it.
            _inFlight.Remove(ended);
            if (!wasRefused) RestAgain();
        }
    }

    /// <summary>Keeps a failed still's reason until a still comes back.</summary>
    public void KeepFailure(PartReason reason)
    {
        lock (_gate)
            _failure = reason;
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

    /// <summary>Keeps a loss as the last one noted, and answers whether it is one not noted before.</summary>
    public bool TakeNewLoss(CameraLoss loss)
    {
        lock (_gate)
        {
            // The whole loss is compared, since two can be over at the same moment. It is never forgotten, or a loss
            // still told of while the camera is mended would be noted again.
            bool isNew = loss != _notedLoss;
            _notedLoss = loss;
            return isNew;
        }
    }

    /// <summary>Whether this failure is the very one of the loss last noted, not another of the same kind.</summary>
    public bool IsNoted(CaptureFailedException failure)
    {
        lock (_gate)
            return ReferenceEquals(failure, _notedLoss?.Failure);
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

    /// <summary>Keeps a still that came back, and answers whether it cleared a failure.</summary>
    public bool KeepStill()
    {
        lock (_gate)
        {
            bool cleared = _failure is not null;
            _failure = null;
            return cleared;
        }
    }

    /// <summary>Lets captures in, once qualification finished in time.</summary>
    public void MarkQualified()
    {
        lock (_gate)
            _qualified = true;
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

    /// <summary>
    /// The module's health from what is held, under the gate: a child the port still holds or the stop couldn't see
    /// gone, the stop, a heat that allows no still, a failure no still has cleared, however long ago, an open camera
    /// that was lost, no qualification yet, and a heat that only slows it, in that order.
    /// </summary>
    private PartHealth HeldHealth(bool childHeld, CameraLoss? lost, HeatAllowance allowed) =>
        (childHeld || _unreaped, _stopped, allowed.MayTakeStills, _failure ?? lost?.Failure.Reason, _qualified) switch
        {
            (true, _, _, _, _) => ModuleDown(PartReason.HardwareFault),
            (_, true, _, _, _) => ModuleDown(PartReason.ProtectionLockout),
            (_, _, false, _, _) => allowed.Health,
            (_, _, _, { } failure, _) => ModuleDown(failure),
            (_, _, _, null, false) => ModuleDown(PartReason.NoResponse),
            _ => allowed.Health
        };

    /// <summary>The module unavailable, for this reason.</summary>
    private static PartHealth ModuleDown(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);
}
