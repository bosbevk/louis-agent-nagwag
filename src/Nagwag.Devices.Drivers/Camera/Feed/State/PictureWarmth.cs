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

    /// <summary>Takes what a picture that has just come said, and says what the camera may do.</summary>
    public HeatStage? Judge(double? celsius)
    {
        long now = clock.GetTimestamp();
        if (celsius is { } said && HeatLimits.CameraCanGive(said))
        {
            _knownSince = now;
            return heat.JudgeCamera(said);
        }

        // A number no camera can have is worth no more than none, so it doesn't begin the time anew.
        _knownSince ??= now;
        return clock.GetElapsedTime(_knownSince.Value, now) >= HeatLimits.LongestWithoutNumber
            ? heat.JudgeCamera(null)
            : heat.JudgeNow();
    }
}
