namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// When the ordinary photo before a burst was taken, in UTC as ISO 8601, how many photos came in since the one before,
/// how many of them the person finder looked at and how many not, the most that waited for it at once, and how many
/// seconds after the last one none waited any more.
/// </summary>
public sealed record FinderCountHoles(string PhotoAtUtc, int Came, int Looked, int NotLooked, int Longest,
    string EmptyAfter);
