namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

/// <summary>A picture that would come too high at the width asked for: how high, and the most.</summary>
public sealed record PictureTooHighHoles(int Height, int Most);
