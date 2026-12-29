namespace Nagwag.Packs.Watch.Messages.Scene.Holes;

/// <summary>The part of the picture somebody was in, and the one they are in now.</summary>
public sealed record MovedHoles(string From, string To);
