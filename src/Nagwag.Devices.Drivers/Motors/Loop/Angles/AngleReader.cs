using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop.Angles;

/// <summary>
/// Reads where both of the head's motors stand, one after the other and each within its deadline. A wire that can't be
/// read is an answer too, never an exception.
/// </summary>
internal sealed class AngleReader(IVoltageInput pan, IVoltageInput tilt, HeadLimits limits, TimeProvider clock)
{
    private readonly BoundedVoltageInput _pan = new(pan, limits.AngleReadDeadline, clock);
    private readonly BoundedVoltageInput _tilt = new(tilt, limits.AngleReadDeadline, clock);

    /// <summary>Reads both angles now, the tilt's too when the pan's gives none.</summary>
    public Answers Read(CancellationToken stopping)
    {
        var panAnswer = Read(_pan, limits.PanCalibration, stopping);
        var tiltAnswer = Read(_tilt, limits.TiltCalibration, stopping);
        return new Answers(panAnswer.Degrees, tiltAnswer.Degrees, panAnswer.CameInTime && tiltAnswer.CameInTime);
    }

    /// <summary>
    /// Reads one motor's angle in degrees from home, or none when its wire says none it can have or can't be read.
    /// </summary>
    private static Answer Read(BoundedVoltageInput angle, MotorCalibration calibration, CancellationToken stopping)
    {
        try
        {
            // Only this thread waits, and it is the loop's own. The deadline and the stop both end the wait.
            double volts = angle.ReadVoltsAsync(stopping).GetAwaiter().GetResult();

            // An angle no pulse stands for is no position either: a turn could never start its motor from there.
            bool isKnown = calibration.TryReadDegrees(volts, out double degrees) && calibration.CanDriveAt(degrees);
            return new Answer(isKnown ? degrees : null, CameInTime: true);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            // Past its deadline, this read or an earlier one may hang still.
            return new Answer(null, CameInTime: false);
        }
        catch (Exception)
        {
            // A wire that says it can't be read has answered.
            return new Answer(null, CameInTime: true);
        }
    }

    /// <summary>Both motors' angles, or none for one that has none, and whether both wires answered in time.</summary>
    internal readonly record struct Answers(double? Pan, double? Tilt, bool CameInTime)
    {
        /// <summary>The axis of each motor that has no angle.</summary>
        public AimAxis[] UnreadAxes => (Pan, Tilt) switch
        {
            (null, null) => [AimAxis.Pan, AimAxis.Tilt],
            (null, _) => [AimAxis.Pan],
            (_, null) => [AimAxis.Tilt],
            _ => []
        };
    }

    /// <summary>One read of a motor's angle: the angle, or none, and whether its wire answered in time.</summary>
    private readonly record struct Answer(double? Degrees, bool CameInTime);
}
