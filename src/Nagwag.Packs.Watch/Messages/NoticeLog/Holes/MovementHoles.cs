namespace Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

/// <summary>When a movement was first heard of, in UTC as ISO 8601, and which sensors noticed it.</summary>
public sealed record MovementHoles(string AtUtc, string Sensors);
