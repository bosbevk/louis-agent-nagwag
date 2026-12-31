using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// One still the camera module took: its JPEG's bytes, to be read and never changed since others may hold the same
/// ones, the moment its sensor says the first row was exposed, when it said, and what it says of its lens.
/// </summary>
public sealed record CameraStill(byte[] Jpeg, DateTimeOffset? SensorTimeUtc, PictureReading Reading)
{
    /// <summary>
    /// Whether <see cref="SensorTimeUtc"/>, which it belongs with, was worked out from the sensor's own steady count,
    /// so it is right even when the clock was corrected during the call. Off, the driver checks the time itself.
    /// </summary>
    public bool IsTimeProven { get; init; }

    /// <summary>
    /// Whether the camera hadn't settled on the light yet when it took this one, so it may be too dark or too bright.
    /// Only a camera that has just been opened gives such a still.
    /// </summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>
    /// How warm the camera's own chip said it was with this still, in °C and just as it was given, or none when it
    /// didn't say.
    /// </summary>
    public double? SensorCelsius { get; init; }

    /// <summary>The picture whoever asked is given, taken at the moment the driver settled on.</summary>
    public CameraFrame ToFrame(DateTimeOffset takenAtUtc) =>
        new(Jpeg, takenAtUtc, Reading) { IsLightUnsettled = IsLightUnsettled };
}
