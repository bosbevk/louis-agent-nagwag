namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A pan the camera refused: the angle asked, and the range it turns in.</summary>
public sealed record PanPastLimitHoles(int Degrees, int MinDegrees, int MaxDegrees);
