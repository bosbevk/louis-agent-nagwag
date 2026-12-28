namespace Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

/// <summary>Between which two times there was no reading, in UTC as ISO 8601, and of which sensors.</summary>
public sealed record GapHoles(string FromUtc, string ToUtc, string Sensors);
