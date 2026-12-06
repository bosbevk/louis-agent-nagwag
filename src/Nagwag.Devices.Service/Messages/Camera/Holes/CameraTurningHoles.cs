namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A pan refused because the camera is still turning: the angle it is turning to.</summary>
public sealed record CameraTurningHoles(int Degrees);
