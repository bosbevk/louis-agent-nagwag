using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// What the camera's driver holds about its module: whether it qualified or stopped, the stills in flight, the last
/// failure and when it came, and whether the sensor's time was last seen. Its health and its readiness are one rule,
/// given with each question whether the port still holds a child.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraModuleState(TimeProvider clock)
{
    /// <summary>
    /// How long a failed still holds the module down before the next request may try it again: provisional, until
    /// the bench measures what a still costs in an event.
    /// </summary>
    internal static readonly TimeSpan FailureHoldOff = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private readonly List<Task> _inFlight = [];
    private bool _qualified;
    private bool _stopped;
    private bool _unreaped;
    private PartReason? _failure;
    private long _failedAt;
    private bool _sensorTimeMissing;

    /// <summary>The module's health now, given whether the port still holds a child it couldn't end.</summary>
    public PartHealth Health(bool childHeld)
    {
        lock (_gate)
            return HeldHealth(childHeld);
    }

    /// <summary>
    /// Refuses a capture or a scene read, for the module's reason, unless its health is ok, given whether the port
    /// still holds a child it couldn't end.
    /// </summary>
    public void ThrowUnlessOk(bool childHeld)
    {
        lock (_gate)
        {
            var health = HeldHealth(childHeld);
            if (health.Reason is { } reason)
                throw new PartFailedException(DevicePart.CameraModule, reason);
        }
    }

    /// <summary>Counts a still in flight, or refuses it once the driver has stopped.</summary>
    public void Enter(Task ended)
    {
        lock (_gate)
        {
            // A stopped module always has a reason, whether or not the port holds a child.
            if (_stopped)
                throw new PartFailedException(DevicePart.CameraModule, HeldHealth(childHeld: false).Reason!.Value);
            _inFlight.Add(ended);
        }
    }

    /// <summary>Lets go of a still that has ended.</summary>
    public void Leave(Task ended)
    {
        lock (_gate)
            _inFlight.Remove(ended);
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

    /// <summary>
    /// The module's health from what is held, under the gate: a child the port still holds or the stop couldn't see
    /// gone, the stop, a failed qualification, no qualification yet, and a still's failure inside its hold-off, in
    /// that order.
    /// </summary>
    private PartHealth HeldHealth(bool childHeld) => (childHeld || _unreaped, _stopped, _qualified, _failure) switch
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
