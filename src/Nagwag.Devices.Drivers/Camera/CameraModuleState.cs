using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// What the camera's driver holds about its module: whether it qualified or stopped, the stills in flight, a child a
/// still left unreaped, the last failure and when it came, and whether the sensor's time was last seen. Its health and
/// its readiness are one rule.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraModuleState(TimeProvider clock)
{
    /// <summary>
    /// How long a failed still holds the module down before the next request may try it again: provisional, until
    /// the bench measures what a still costs in an event.
    /// </summary>
    internal static readonly TimeSpan FailureHoldOff = TimeSpan.FromSeconds(30);

    /// <summary>What the stop is told of a child an earlier still left unreaped: not seen gone.</summary>
    private static readonly Task<bool> ChildNotGone = Task.FromResult(false);

    private readonly Lock _gate = new();
    private readonly List<Task<bool>> _inFlight = [];
    private bool _qualified;
    private bool _stopped;
    private bool _unreaped;
    private bool _childLeftBehind;
    private PartReason? _failure;
    private long _failedAt;
    private bool _sensorTimeMissing;

    /// <summary>The module's health, as held now.</summary>
    public PartHealth Health()
    {
        lock (_gate)
            return HeldHealth();
    }

    /// <summary>Refuses a capture or a scene read, for the module's reason, unless its health is ok.</summary>
    public void ThrowUnlessOk()
    {
        lock (_gate)
        {
            var health = HeldHealth();
            if (health.Reason is { } reason)
                throw new PartFailedException(DevicePart.CameraModule, reason);
        }
    }

    /// <summary>Counts a still in flight, or refuses it once the driver has stopped.</summary>
    public void Enter(Task<bool> gone)
    {
        lock (_gate)
        {
            if (_stopped)
                throw new PartFailedException(DevicePart.CameraModule, HeldHealth().Reason!.Value);
            _inFlight.Add(gone);
        }
    }

    /// <summary>Lets go of a still that has ended.</summary>
    public void Leave(Task<bool> gone)
    {
        lock (_gate)
            _inFlight.Remove(gone);
    }

    /// <summary>Keeps a failed still's reason, and when it came, on the monotonic clock.</summary>
    public void KeepFailure(PartReason reason)
    {
        lock (_gate)
        {
            _failure = reason;
            _failedAt = clock.GetTimestamp();
        }
    }

    /// <summary>Keeps a still that came back, and answers whether it cleared a failure.</summary>
    public bool KeepStill()
    {
        lock (_gate)
        {
            // The port starts no child while it still holds one, so a still that came back proves any earlier one gone.
            _childLeftBehind = false;
            bool cleared = _failure is not null;
            _failure = null;
            return cleared;
        }
    }

    /// <summary>Keeps that a still ended with its child unreaped, until a later still comes back.</summary>
    public void MarkChildLeftBehind()
    {
        lock (_gate)
            _childLeftBehind = true;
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
    /// Marks the driver stopped, at the first stop only, and gives every still then in flight, with a child an earlier
    /// still left unreaped as one not gone.
    /// </summary>
    public Task<bool[]>? TakeTheStop()
    {
        lock (_gate)
        {
            if (_stopped)
                return null;
            _stopped = true;

            // That child may still hold the camera the stop frees, so the stop fails at once rather than say clean.
            List<Task<bool>> waits = [.. _inFlight];
            if (_childLeftBehind)
                waits.Add(ChildNotGone);
            return Task.WhenAll(waits);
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

    /// <summary>
    /// The module's health from what is held, under the gate: a child the stop couldn't see gone, the stop, a failed
    /// qualification, no qualification yet, and a still's failure inside its hold-off, in that order.
    /// </summary>
    private PartHealth HeldHealth() => (_unreaped, _stopped, _qualified, _failure) switch
    {
        (true, _, _, _) => ModuleDown(PartReason.HardwareFault),
        (_, true, _, _) => ModuleDown(PartReason.ProtectionLockout),
        (_, _, false, { } failure) => ModuleDown(failure),
        (_, _, false, null) => ModuleDown(PartReason.NoResponse),
        (_, _, true, { } failure) when clock.GetElapsedTime(_failedAt) < FailureHoldOff => ModuleDown(failure),
        _ => PartHealth.Ok(DevicePart.CameraModule)
    };

    /// <summary>The module unavailable, for this reason.</summary>
    private static PartHealth ModuleDown(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);
}
