namespace Nagwag.Packs.Watch.Messages.PhotoLog.Holes;

/// <summary>When the movement began that the photo was for, in UTC as ISO 8601, and the kind of fault.</summary>
public sealed record PhotoFaultHoles(string MovementAtUtc, string Fault);
