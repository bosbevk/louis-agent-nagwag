namespace Nagwag.Devices.Service.Messages.Camera.Holes.Watching;

/// <summary>How many whole seconds, rounded up, a closed camera still rests before a watch may have it open.</summary>
public sealed record WatchWaitsForRestHoles(int Seconds);
