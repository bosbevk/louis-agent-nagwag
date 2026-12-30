namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;

/// <summary>When a photo was taken, in UTC as ISO 8601, and how many before it no model read.</summary>
public sealed record SkippedHoles(string PhotoAtUtc, int Skipped);
