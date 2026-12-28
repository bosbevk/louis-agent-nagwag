namespace Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

/// <summary>Since when there is no reading, in UTC as ISO 8601, and of which sensors.</summary>
public sealed record CantHearHoles(string SinceUtc, string Sensors);
