namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes;

/// <summary>When the first movement began that it was for, in UTC as ISO 8601, and the kind of fault.</summary>
public sealed record AwakeFaultHoles(string MovementAtUtc, string Fault);
