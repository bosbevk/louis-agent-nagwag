namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

/// <summary>A sharpness past its limit: the one asked for, and the least and the most.</summary>
public sealed record SharpnessPastLimitHoles(double Sharpness, double Least, double Most);
