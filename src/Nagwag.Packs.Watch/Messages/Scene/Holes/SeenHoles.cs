namespace Nagwag.Packs.Watch.Messages.Scene.Holes;

/// <summary>When one of a scene was first and last seen, as the person reads times.</summary>
public sealed record SeenHoles(string Since, string LastSeen);
