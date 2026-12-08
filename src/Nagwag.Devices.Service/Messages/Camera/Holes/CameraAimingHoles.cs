namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>
/// A job refused because the controller is still aiming the head: the pan and the tilt it is turning to.
/// </summary>
public sealed record CameraAimingHoles(int PanDegrees, int TiltDegrees);
