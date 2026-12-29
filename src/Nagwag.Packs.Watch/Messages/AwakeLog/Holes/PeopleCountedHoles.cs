namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes;

/// <summary>
/// When a photo was taken, in UTC as ISO 8601, the reader's count in the form's own word, and how many people it listed
/// and how many have a box.
/// </summary>
public sealed record PeopleCountedHoles(string PhotoAtUtc, string Counted, int Listed, int Boxed);
