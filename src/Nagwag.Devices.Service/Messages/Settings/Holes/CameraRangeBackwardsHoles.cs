namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>
/// A start refused for an axis's range set the wrong way round: the axis, and its two keys with the angles they set.
/// </summary>
public sealed record CameraRangeBackwardsHoles(
    string Axis,
    string MinKey,
    int MinDegrees,
    string MaxKey,
    int MaxDegrees);
