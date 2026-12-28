namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

/// <summary>A part that is too small: its full name, the least a side may be, and its own two sides.</summary>
public sealed record PartTooSmallHoles(string Name, double Least, double Width, double Height);
