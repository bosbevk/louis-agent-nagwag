using Nagwag.Devices.Contract.Health.Reporting.Temperatures;

namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// Decides from the temperatures it is handed how much the camera may do. The worse of the two chips counts, and a
/// number that is missing, or that no such chip can have, never counts as cool.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
internal sealed class HeatRule(HeatLimits limits)
{
    // What each chip said last, or none when that was no number it can have.
    private double? _pi;
    private double? _camera;

    /// <summary>What the camera may do now, or none while nobody can say how warm the Pi's chip is.</summary>
    public HeatStage? Stage { get; private set; }

    /// <summary>Takes one more reading of the Pi's chip, or none, and says what the camera may do.</summary>
    public HeatStage? JudgePi(double? celsius)
    {
        _pi = celsius is { } given && ThermometerRange.Includes(Thermometer.PiChip, given) ? given : null;

        return Judge();
    }

    /// <summary>
    /// Takes what the camera's chip said with one more photo, or that it said nothing, and says what the camera may do.
    /// </summary>
    public HeatStage? JudgeCamera(double? celsius)
    {
        _camera = celsius is { } given && HeatLimits.CameraCanGive(given) ? given : null;

        return Judge();
    }

    /// <summary>Puts what both chips said last beside the stage it was in.</summary>
    private HeatStage? Judge()
    {
        var (pi, camera) = (StageOf(_pi, limits.Pi), StageOf(_camera, limits.Camera));
        var worse = pi > camera ? pi : camera;

        return Stage = Stage switch
        {
            // Cool chips alone don't end a stop, however long they stay cool.
            HeatStage.Stopped => HeatStage.Stopped,

            // Too warm ends lower than it began, or the camera would open and close again and again at one limit.
            HeatStage.Warm when _pi < limits.Pi.Back && _camera < limits.Camera.Back => HeatStage.Normal,
            HeatStage.Warm => worse is HeatStage.Stopped ? HeatStage.Stopped : HeatStage.Warm,

            // The camera says nothing before its first photo, so its silence is no reason against it. The Pi's is.
            _ => _pi is null && worse is HeatStage.Normal ? null : worse
        };
    }

    /// <summary>How bad this chip's number is by its own limits. One without a number has nothing bad to say.</summary>
    private static HeatStage StageOf(double? celsius, ChipLimits limits) => celsius switch
    {
        _ when celsius >= limits.Stop => HeatStage.Stopped,
        _ when celsius >= limits.Warm => HeatStage.Warm,
        _ => HeatStage.Normal
    };
}
