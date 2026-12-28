namespace Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

/// <summary>Since when there are readings again, in UTC as ISO 8601, and of which sensors.</summary>
public sealed record HeardAgainHoles(string AtUtc, string Sensors);
