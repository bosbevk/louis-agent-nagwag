namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A job refused because a caller is still moving one axis: the axis, and the angle it is moving to.</summary>
public sealed record CameraTurningHoles(string Axis, int Degrees);
