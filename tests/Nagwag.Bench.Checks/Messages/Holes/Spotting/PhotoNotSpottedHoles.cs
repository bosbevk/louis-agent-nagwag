namespace Nagwag.Bench.Checks.Messages.Holes.Spotting;

/// <summary>One photo the spotter couldn't look at: its file's name, why, and how long it was waited for.</summary>
public sealed record PhotoNotSpottedHoles(string Photo, string Why, long Milliseconds);
