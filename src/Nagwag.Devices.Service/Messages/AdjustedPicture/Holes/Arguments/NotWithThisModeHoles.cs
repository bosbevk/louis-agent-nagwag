namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;

/// <summary>A value of another mode: its full name, the mode asked for, and the one it goes with.</summary>
public sealed record NotWithThisModeHoles(string Name, string Mode, string RightMode);
