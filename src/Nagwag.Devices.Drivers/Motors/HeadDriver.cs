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
/// The head's driver, over its two motors and their angle wires. It knows where the head stands from steady readings,
/// stops both motors whenever it doesn't, and refuses every aim, since it can't turn the head yet.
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
    /// Stops both motors and waits until the head is steady, turning nothing. One that fails goes on being watched and
    /// may be found later, while one its caller gives up on is stopped for good.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (TryStartTheLoop()) await _loop.FirstVerdict.WaitAsync(cancellationToken);

            // Once more, for a caller who gave up just as the head settled.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            // Not waited for, since a motor that hangs would hold the caller who has just left.
            _ = SignalTheStop();
            throw;
        }

        if (State.CheckPosition().Reason is { } reason) throw Failure(reason);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken)
            : Task.FromResult<IReadOnlyList<PartHealth>>([State.CheckPosition()]);

    /// <summary>
    /// Refuses every aim at once and turns nothing: with the first reason the head may not turn, then as past the
    /// reach.
    /// </summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
        if (State.CheckPosition().Reason is { } reason) return Task.FromException(Failure(reason));
        if (!Reach.Allows(aim)) return Task.FromException(new ArgumentOutOfRangeException(nameof(aim), aim, null));

        // Nothing here can turn the head, so an aim it could reach fails too, never as a turn that landed.
        return Task.FromException(Failure(PartReason.HardwareFault));
    }

    /// <summary>
    /// Stops both motors and ends the loop, and walks away as a cancellation when the caller's token ends, even from a
    /// motor that hangs. It fails when a motor couldn't be stopped, and a second stop says the same and tells neither.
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
            return _ending ??= EndTheLoopAsync(_running);
        }
    }

    /// <summary>
    /// Tells the loop to end, lets the stop's token go once nothing holds it, and fails when a motor isn't off by then.
    /// </summary>
    private async Task EndTheLoopAsync(Task? running)
    {
        await _stopping.CancelAsync();
        if (running is not null) await running;
        _stopping.Dispose();

        // Asked last, once both motors have been told. A driver that never started told neither, so none failed it.
        if (running is not null && !State.AreBothOff) throw Failure(PartReason.HardwareFault);
    }

    /// <summary>The failure of the head's position, for this reason.</summary>
    private static PartFailedException Failure(PartReason reason) => new(DevicePart.HeadPosition, reason);
}
