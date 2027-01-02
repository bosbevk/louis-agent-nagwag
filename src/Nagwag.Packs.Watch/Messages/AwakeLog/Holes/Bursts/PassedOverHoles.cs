namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// When the ordinary photo before a burst was taken, in UTC as ISO 8601, and how many numbers of the Eye's queue were
/// passed over.
/// </summary>
public sealed record PassedOverHoles(string PhotoAtUtc, long Passed);
