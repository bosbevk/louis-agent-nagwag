namespace Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;

/// <summary>One moment of somebody's way: when, who, and how far from the left in percent.</summary>
public sealed record MomentHoles(string Time, string Who, int At);
