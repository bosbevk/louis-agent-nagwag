namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>A start refused for a camera range that leaves out straight ahead: its two ends.</summary>
public sealed record CameraRangeWithoutStraightAheadHoles(int MinDegrees, int MaxDegrees);
