namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>A start refused for a camera range set the wrong way round: the two angles as set.</summary>
public sealed record CameraRangeBackwardsHoles(int MinDegrees, int MaxDegrees);
