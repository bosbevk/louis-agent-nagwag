namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes;

/// <summary>When a photo was taken, in UTC as ISO 8601, and why somebody in it has no number yet.</summary>
public sealed record WaitingHoles(string PhotoAtUtc, string Why);
