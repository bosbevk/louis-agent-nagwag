namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// When an event began, in UTC as ISO 8601, how many of its photos were lost, why, in fixed words, and when the last of
/// them was known to be.
/// </summary>
public sealed record LostHoles(string EventAtUtc, long Photos, string Why, string AtUtc);
