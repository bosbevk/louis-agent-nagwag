namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

/// <summary>A picture that would come too low at the width asked for: how high, and the least.</summary>
public sealed record PictureTooLowHoles(int Height, int Least);
