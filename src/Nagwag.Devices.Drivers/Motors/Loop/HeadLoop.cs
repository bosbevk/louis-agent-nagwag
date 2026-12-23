using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// The head's one loop, and the only thing that ever tells a motor anything: it stops both motors as it starts and as
/// it ends, and reads both angles once a period in between. A part that throws becomes the head's fault, never the
/// loop's end.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadLoop
{
    private readonly TaskCompletionSource _firstPass = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IPulseOutput _panPulse;
    private readonly IPulseOutput _tiltPulse;
    private readonly BoundedVoltageInput _panAngle;
    private readonly BoundedVoltageInput _tiltAngle;
    private readonly HeadState _state;
    private readonly HeadLimits _limits;
    private readonly TimeProvider _clock;

    /// <summary>A loop over these two motors and their angle wires, which keeps what it finds in this state.</summary>
    public HeadLoop(IPulseOutput panPulse, IVoltageInput panAngle, IPulseOutput tiltPulse, IVoltageInput tiltAngle,
        HeadState state, HeadLimits limits, TimeProvider clock)
    {
        _panPulse = panPulse;
        _tiltPulse = tiltPulse;
        _panAngle = new BoundedVoltageInput(panAngle, limits.AngleReadDeadline, clock);
        _tiltAngle = new BoundedVoltageInput(tiltAngle, limits.AngleReadDeadline, clock);
        _state = state;
        _limits = limits;
        _clock = clock;
    }

    /// <summary>Done once the first pass is, or once the loop has ended without one.</summary>
    public Task FirstPass => _firstPass.Task;

    /// <summary>
    /// Runs on its caller's thread until the token is cancelled. Give it a thread of its own, since a motor that hangs
    /// holds that thread for as long as it likes.
    /// </summary>
    public void Run(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(_limits.LoopPeriod, _clock);

        // Before anything else, whatever the last program left on.
        StopBoth();

        do
        {
            Pass(stopping);
            _firstPass.TrySetResult();
        } while (WaitForTheNextPass(timer, stopping));

        // The last act too, whatever the state says: being told to stop once too often harms no motor.
        StopBoth();
    }

    /// <summary>Reads both angles, one after the other.</summary>
    private void Pass(CancellationToken stopping)
    {
        Read(_panAngle, stopping);
        Read(_tiltAngle, stopping);

        // Nothing judges what was read, so nobody can say where the head stands.
        _state.LosePosition();
        _state.FinishPass();
    }

    /// <summary>Reads one angle wire, and goes on when it can't be read.</summary>
    private static void Read(BoundedVoltageInput angle, CancellationToken stopping)
    {
        try
        {
            // Only this thread waits, and it is the loop's own. The deadline and the stop both end the wait.
            angle.ReadVoltsAsync(stopping).GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // An angle nobody could read is a position nobody knows, which the pass keeps.
        }
    }

    /// <summary>Tells both motors to stop, the second even when the first can't be.</summary>
    private void StopBoth()
    {
        Stop(AimAxis.Pan, _panPulse);
        Stop(AimAxis.Tilt, _tiltPulse);
    }

    /// <summary>Tells one motor to stop, and keeps whether it did.</summary>
    private void Stop(AimAxis axis, IPulseOutput pulse)
    {
        try
        {
            pulse.StopPulse();
            _state.KeepOff(axis);
        }
        catch (Exception)
        {
            _state.KeepFailedCall(axis);
        }
    }

    /// <summary>Waits for the period to end, and says no when the stop came instead.</summary>
    private static bool WaitForTheNextPass(PeriodicTimer timer, CancellationToken stopping)
    {
        try
        {
            return timer.WaitForNextTickAsync(stopping).AsTask().GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
