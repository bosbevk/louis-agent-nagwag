namespace Nagwag.Packs.Watch.Messages.PhotoLog.Holes;

/// <summary>When the movement began that the photo was for, in UTC as ISO 8601, and what became of the photo.</summary>
public sealed record PhotoHoles(string MovementAtUtc, string Outcome);
