using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// What the pictures of one opening say of the camera's warmth, told to its heat as each comes. One picture without a
/// number is no lost reading, since the next is there at once. Several seconds of them are.
/// </summary>
internal sealed class PictureWarmth(CameraHeat heat, TimeProvider clock)
{
    // The first picture, or the last one with a number that counts.
    private long? _knownSince;

    // Whether the last picture came without a number. While no picture comes at all this stays as it was, since a
    // camera that sends nothing has failed, which is another trouble than its heat.
    private bool _isMissing;

    /// <summary>Takes what a picture that has just come said, and says what the camera may do.</summary>
    public HeatStage? Judge(double? celsius)
    {
        long now = clock.GetTimestamp();
        _isMissing = !(celsius is { } given && ThermometerRange.Includes(Thermometer.CameraChip, given));
        if (!_isMissing)
        {
            _knownSince = now;
            return heat.JudgeCamera(celsius);
        }

        // A number no camera can have is worth no more than none, so it doesn't begin the time anew.
        _knownSince ??= now;
        return JudgeNow();
    }

    /// <summary>
    /// Takes what the camera had said of its warmth as a picture or its opening failed. A failure without a number a
    /// camera can have says nothing of its heat.
    /// </summary>
    public void JudgeFailure(CaptureFailedException failure)
    {
        // Only a photo that came alone counts as fallen silent, so a failure with no number never reaches the heat.
        if (failure.SensorCelsius is { } given && ThermometerRange.Includes(Thermometer.CameraChip, given))
            heat.JudgeFailedPhoto(given, failure.HadTheCamera);
    }

    /// <summary>What the camera may do now, between two pictures or before the first.</summary>
    public HeatStage? JudgeNow() =>
        _isMissing && _knownSince is { } since && clock.GetElapsedTime(since) >= HeatLimits.LongestWithoutNumber
            ? heat.JudgeCamera(null)
            : heat.JudgeNow();
}
