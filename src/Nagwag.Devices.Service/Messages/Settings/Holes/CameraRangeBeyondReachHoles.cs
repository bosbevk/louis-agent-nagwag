namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>A start refused for a camera range wider than the camera turns: the range set, and its reach.</summary>
public sealed record CameraRangeBeyondReachHoles(
    int MinDegrees,
    int MaxDegrees,
    int ReachMinDegrees,
    int ReachMaxDegrees);
