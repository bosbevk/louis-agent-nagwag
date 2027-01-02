namespace Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;

/// <summary>
/// One stretch of somebody's way: the times, who, what they did, and from where to where in percent.
/// </summary>
public sealed record LegHoles(string From, string To, string Who, string Way, int Start, int End);
