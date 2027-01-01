namespace Nagwag.Packs.Watch.Messages.PhotoLog.Holes;

/// <summary>What the Eye's watch has of the camera, and why that isn't an open one, both by the Eye's codes.</summary>
public sealed record WatchClosedHoles(string State, string Reason);
