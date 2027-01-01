namespace Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;

/// <summary>When one who is gone was first and last seen, as the person reads times, and which way they went.</summary>
public sealed record WayOutHoles(string Since, string LastSeen, string Way);
