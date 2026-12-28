namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes;

/// <summary>When the first movement began that it was for, in UTC as ISO 8601, and what came of it.</summary>
public sealed record AwakeHoles(string MovementAtUtc, string Outcome);
