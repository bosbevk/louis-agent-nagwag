namespace Nagwag.Packs.Watch.Messages.HealthTool.Holes;

/// <summary>How warm the Pi's chip was, in whole degrees, and how many whole seconds before the Eye answered.</summary>
public sealed record PiReadHoles(int Celsius, long Seconds);
