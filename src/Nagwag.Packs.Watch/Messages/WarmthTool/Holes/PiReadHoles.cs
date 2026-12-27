namespace Nagwag.Packs.Watch.Messages.WarmthTool.Holes;

/// <summary>How warm the Pi's chip was, in whole degrees, and how long ago that was read, in words.</summary>
public sealed record PiReadHoles(int Celsius, string Age);
