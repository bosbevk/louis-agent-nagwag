using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// One still the camera module took: its JPEG's bytes, which the caller owns, the moment its sensor says the first
/// row was exposed, when it said, and what it says of its lens.
/// </summary>
public sealed record CameraStill(byte[] Jpeg, DateTimeOffset? SensorTimeUtc, PictureReading Reading);
