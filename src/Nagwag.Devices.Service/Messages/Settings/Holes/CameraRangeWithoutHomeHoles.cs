namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>
/// A start refused for an axis's range that leaves out its home angle, 0: the axis, and its two keys with their ends.
/// </summary>
public sealed record CameraRangeWithoutHomeHoles(
    string Axis,
    string MinKey,
    int MinDegrees,
    string MaxKey,
    int MaxDegrees);
