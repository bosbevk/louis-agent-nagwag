namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A move the camera refused: the axis, the angle asked, and the range that axis moves in.</summary>
public sealed record AimPastLimitHoles(string Axis, int Degrees, int MinDegrees, int MaxDegrees);
