using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// The head's driver, over its two motors and their angle wires. It stops both motors as it starts and as it stops, and
/// refuses every aim, since it can't yet say where the head stands.
/// </summary>
/// <remarks>
/// Ports and Adapters: the loop is written once, over <see cref="IPulseOutput"/> and <see cref="IVoltageInput"/>, so
/// the pretend motors and the real ones run the very same code. The driver tells no motor anything itself and owns no
/// port, so whoever made a port lets it go.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeadDriver : IAimMount, IQualifies, IStops, IAsyncDisposable
{
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly HeadLoop _loop;
    private readonly HeadLimits _limits;
    private Task? _running;
    private Task? _ending;

    /// <summary>A driver over these motors and their angle wires, within these limits, that hasn't started.</summary>
    public HeadDriver(IPulseOutput panPulse, IVoltageInput panAngle, IPulseOutput tiltPulse, IVoltageInput tiltAngle,
        HeadLimits limits, TimeProvider clock)
    {
        _limits = limits;
        State = new HeadState(limits, clock);
        _loop = new HeadLoop(panPulse, panAngle, tiltPulse, tiltAngle, State, limits, clock);
    }

    /// <summary>What the driver holds of the head.</summary>
    internal HeadState State { get; }

    /// <inheritdoc />
    public AimAngles Aim => State.Aim;

    /// <inheritdoc />
    public AimReach Reach => _limits.Reach;

    /// <summary>
    /// Stops both motors and starts the loop that watches them. It fails with the first reason the head may not turn,
    /// and the loop goes on.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        if (TryStartTheLoop()) await _loop.FirstPass.WaitAsync(cancellationToken);

        if (State.CheckPosition().Reason is { } reason) throw Failure(reason);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken)
            : Task.FromResult<IReadOnlyList<PartHealth>>([State.CheckPosition()]);

    /// <summary>Refuses every aim at once, with the first reason the head may not turn, and turns nothing.</summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled(cancellationToken)
            // Nothing here can turn the head, so with no other reason that is one, never a turn that landed.
            : Task.FromException(Failure(State.CheckPosition().Reason ?? PartReason.HardwareFault));

    /// <summary>
    /// Stops both motors and ends the loop, and walks away as a cancellation when the caller's token ends, even from a
    /// motor that hangs. A second stop tells no motor anything.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken) => SignalTheStop().WaitAsync(cancellationToken);

    /// <summary>Signals the stop, and waits for nothing that may hang.</summary>
    public ValueTask DisposeAsync()
    {
        SignalTheStop();
        return ValueTask.CompletedTask;
    }

    /// <summary>Starts the loop the first time it is asked, and says no once the driver was stopped.</summary>
    private bool TryStartTheLoop()
    {
        lock (_gate)
        {
            if (_ending is not null) return false;

            // A real thread of its own: a motor that hangs holds it, and never one the rest of the program needs.
            _running ??= Task.Factory.StartNew(() => _loop.Run(_stopping.Token), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return true;
        }
    }

    /// <summary>Marks the driver stopped, for good, and gives the loop's end to wait for.</summary>
    private Task SignalTheStop()
    {
        lock (_gate)
        {
            State.MarkStopped();
            return _ending ??= EndTheLoopAsync(_running ?? Task.CompletedTask);
        }
    }

    /// <summary>Tells the loop to end, and lets the stop's token go once nothing holds it any more.</summary>
    private async Task EndTheLoopAsync(Task running)
    {
        await _stopping.CancelAsync();
        await running;
        _stopping.Dispose();
    }

    /// <summary>The failure of the head's position, for this reason.</summary>
    private static PartFailedException Failure(PartReason reason) => new(DevicePart.HeadPosition, reason);
}
