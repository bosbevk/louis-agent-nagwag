namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;

/// <summary>
/// When a photo was taken, in UTC as ISO 8601, and of somebody in it: their number, which part of it they are in, how
/// they stand, and what is new about them. Each is one of a fixed few, and none is a model's own words.
/// </summary>
public sealed record PersonSeenHoles(string PhotoAtUtc, string Number, string Spot, string Posture, string News);
