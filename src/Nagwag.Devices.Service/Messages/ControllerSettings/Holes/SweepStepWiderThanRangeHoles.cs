namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>
/// A start refused for a sweep step wider than the camera's pan range: the step, and the pan's two keys and ends.
/// </summary>
public sealed record SweepStepWiderThanRangeHoles(
    int SweepStepDegrees,
    string MinKey,
    int MinDegrees,
    string MaxKey,
    int MaxDegrees);
