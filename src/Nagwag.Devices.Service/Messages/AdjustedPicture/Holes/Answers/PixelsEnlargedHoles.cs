namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;

/// <summary>The size of a picture that was enlarged, and the sensor's own pixels it was made from.</summary>
public sealed record PixelsEnlargedHoles(int Width, int Height, int RealWidth, int RealHeight);
