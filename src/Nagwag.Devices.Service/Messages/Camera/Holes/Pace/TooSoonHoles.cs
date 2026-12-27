namespace Nagwag.Devices.Service.Messages.Camera.Holes.Pace;

/// <summary>A picture refused before its time: how many whole seconds are left until one may be taken.</summary>
public sealed record TooSoonHoles(int SecondsLeft);
