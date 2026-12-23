using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// The head's one loop, and the only thing that ever tells a motor anything: it reads both angles once a period, says
/// where the head stands, and stops both motors as it starts, as it ends and while nobody knows. A part that throws
/// becomes the head's fault, never the loop's end.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadLoop
{
    private readonly TaskCompletionSource _firstVerdict = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IPulseOutput _panPulse;
    private readonly IPulseOutput _tiltPulse;
    private readonly BoundedVoltageInput _panAngle;
    private readonly BoundedVoltageInput _tiltAngle;
    private readonly SteadyRun _run;
    private readonly HeadState _state;
    private readonly HeadLimits _limits;
    private readonly TimeProvider _clock;
    private long _unsettledSince;

    /// <summary>A loop over these two motors and their angle wires, which keeps what it finds in this state.</summary>
    public HeadLoop(IPulseOutput panPulse, IVoltageInput panAngle, IPulseOutput tiltPulse, IVoltageInput tiltAngle,
        HeadState state, HeadLimits limits, TimeProvider clock)
    {
        _panPulse = panPulse;
        _tiltPulse = tiltPulse;
        _panAngle = new BoundedVoltageInput(panAngle, limits.AngleReadDeadline, clock);
        _tiltAngle = new BoundedVoltageInput(tiltAngle, limits.AngleReadDeadline, clock);
        _run = new SteadyRun(limits, clock);
        _state = state;
        _limits = limits;
        _clock = clock;
    }

    /// <summary>
    /// Done once the head has settled, once its time to settle is over, or once the loop has ended, however it ended.
    /// </summary>
    public Task FirstVerdict => _firstVerdict.Task;

    /// <summary>
    /// Runs on its caller's thread until the token is cancelled. Give it a thread of its own, since a motor that hangs
    /// holds that thread for as long as it likes.
    /// </summary>
    public void Run(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(_limits.LoopPeriod, _clock);

        // Before anything else, whatever the last program left on.
        StopBoth();

        try
        {
            _unsettledSince = _clock.GetTimestamp();
            do
            {
                if (Pass(stopping)) _firstVerdict.TrySetResult();
            } while (WaitForTheNextPass(timer, stopping));
        }
        finally
        {
            // The last act too, whatever the state says: being told to stop once too often harms no motor.
            StopBoth();
            _firstVerdict.TrySetResult();
        }
    }

    /// <summary>
    /// Reads both angles, one after the other, and stops both motors while nobody knows where the head stands. It says
    /// whether the head stands steady, or has had all its time to.
    /// </summary>
    private bool Pass(CancellationToken stopping)
    {
        double? pan = Read(_panAngle, _limits.PanCalibration, stopping);
        double? tilt = Read(_tiltAngle, _limits.TiltCalibration, stopping);
        bool isJudged = Judge(pan, tilt);
        _state.FinishPass();

        // In every such pass, not only the first: a head that stands nobody knows where must never be driven.
        if (_state.CheckPosition().Reason is PartReason.PositionLost) StopBoth();
        return isJudged;
    }

    /// <summary>
    /// Keeps what one pass's angles say of where the head stands, and says whether it stands steady, or has had all its
    /// time to.
    /// </summary>
    private bool Judge(double? pan, double? tilt)
    {
        if (pan is { } panDegrees && tilt is { } tiltDegrees)
        {
            _run.Count(new SteadyRun.Reading(panDegrees, tiltDegrees));
        }
        else
        {
            _run.StartAgain();
            _state.LosePosition();
        }

        if (_run.Settled is { } settled)
        {
            _state.Settle(settled.ToAim());
            _unsettledSince = _clock.GetTimestamp();
            return true;
        }

        if (_clock.GetElapsedTime(_unsettledSince) < _limits.SettleBound) return false;

        _state.LosePosition();
        return true;
    }

    /// <summary>Reads one motor's angle in degrees from home, or none when its wire doesn't say one.</summary>
    private static double? Read(BoundedVoltageInput angle, MotorCalibration calibration, CancellationToken stopping)
    {
        try
        {
            // Only this thread waits, and it is the loop's own. The deadline and the stop both end the wait.
            double volts = angle.ReadVoltsAsync(stopping).GetAwaiter().GetResult();
            return calibration.TryReadDegrees(volts, out double degrees) ? degrees : null;
        }
        catch (Exception)
        {
            return null;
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
        // Letting go of a motor can move it, so what was read before no longer counts. One already off stays put.
        if (_state.PulseOf(axis) is not PulseState.Off) _run.StartAgain();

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
