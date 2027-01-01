namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Sets;

/// <summary>How many photos went one by one, and why, in fixed words.</summary>
public sealed record SinglePicturesHoles(int Count, string Why);
