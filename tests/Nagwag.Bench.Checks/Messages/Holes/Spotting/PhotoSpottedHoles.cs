namespace Nagwag.Bench.Checks.Messages.Holes.Spotting;

/// <summary>One photo the spotter looked at: its file's name, its boxes with kinds and scores, and its time.</summary>
public sealed record PhotoSpottedHoles(string Photo, int Boxes, string Found, long Milliseconds);
