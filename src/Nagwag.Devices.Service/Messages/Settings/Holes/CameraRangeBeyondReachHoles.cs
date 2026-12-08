namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>
/// A start refused for an axis's range wider than the camera moves on that axis: the axis, its two keys with the
/// range set, and the camera's reach on it.
/// </summary>
public sealed record CameraRangeBeyondReachHoles(
    string Axis,
    string MinKey,
    int MinDegrees,
    string MaxKey,
    int MaxDegrees,
    int ReachMinDegrees,
    int ReachMaxDegrees);
