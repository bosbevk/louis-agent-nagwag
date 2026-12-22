namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// One still the camera module took: its JPEG's bytes, which the caller owns, and the moment its sensor says the first
/// row was exposed, when it said.
/// </summary>
public sealed record CameraStill(byte[] Jpeg, DateTimeOffset? SensorTimeUtc);
