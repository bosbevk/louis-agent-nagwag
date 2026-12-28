namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

/// <summary>A picture asked for too dark or too light: the exposure steps, and the least and the most.</summary>
public sealed record LightPastLimitHoles(double Ev, double Least, double Most);
