namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>A start refused for a sweep step wider than the camera's range: the step, and the range set.</summary>
public sealed record SweepStepWiderThanRangeHoles(int SweepStepDegrees, int MinDegrees, int MaxDegrees);
