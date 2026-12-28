namespace Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

/// <summary>When the movement a second sensor noticed too began, in UTC as ISO 8601, and that sensor.</summary>
public sealed record JoinedHoles(string MovementAtUtc, string Sensors);
