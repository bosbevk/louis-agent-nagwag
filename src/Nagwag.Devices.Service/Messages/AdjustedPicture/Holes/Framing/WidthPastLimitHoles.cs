namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

/// <summary>A picture asked for too narrow or too wide: the pixels asked for, and the least and the most.</summary>
public sealed record WidthPastLimitHoles(int Width, int Least, int Most);
