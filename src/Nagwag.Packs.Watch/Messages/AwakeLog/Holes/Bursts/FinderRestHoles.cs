namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// The same as <see cref="FinderCountHoles"/> tells of a burst, of the photos that no burst's line has at the end.
/// </summary>
public sealed record FinderRestHoles(int Came, int Looked, int NotLooked, int Longest, string EmptyAfter);
