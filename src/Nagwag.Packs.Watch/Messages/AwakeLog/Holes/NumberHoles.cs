namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes;

/// <summary>When a photo was taken, in UTC as ISO 8601, somebody's number in it, and why they have it.</summary>
public sealed record NumberHoles(string PhotoAtUtc, int Number, string Why);
