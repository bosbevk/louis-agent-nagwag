namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Verdicts;

/// <summary>
/// When a photo was taken, in UTC as ISO 8601, how many people its description counts, and how many it lists.
/// </summary>
public sealed record CountLeftOutHoles(string PhotoAtUtc, int Counted, int Listed);
