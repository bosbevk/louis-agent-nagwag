namespace Nagwag.Devices.Service.Messages.Camera.Holes.Pace;

/// <summary>
/// A picture refused before its time: at most one that is asked for in how many seconds, and how many whole seconds are
/// left until the next.
/// </summary>
public sealed record TooSoonHoles(int Pace, int SecondsLeft);
