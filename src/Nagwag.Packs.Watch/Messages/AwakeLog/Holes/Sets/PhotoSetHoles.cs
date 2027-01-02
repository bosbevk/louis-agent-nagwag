namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Sets;

/// <summary>
/// When the newest photo of a set was taken, in UTC, how the set went, what came of it and how long that took.
/// </summary>
public sealed record PhotoSetHoles(string PhotoAtUtc, string Way, string Outcome, long Milliseconds);
