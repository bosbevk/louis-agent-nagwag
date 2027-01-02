namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Rows;

/// <summary>Whom only the row of waiting photos found in one, and how long after that came in.</summary>
public sealed record OnlyInTheRowHoles(string PhotoAtUtc, int People, int Animals, string Seconds);
