namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// The three limits of one chip, in °C: under which it is cool enough again, from which it is too warm, and from which
/// the camera stops.
/// </summary>
public sealed record ChipLimits(double Back, double Warm, double Stop);
