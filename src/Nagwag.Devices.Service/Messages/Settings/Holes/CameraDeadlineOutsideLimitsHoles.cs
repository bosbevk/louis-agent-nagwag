namespace Nagwag.Devices.Service.Messages.Settings.Holes;

/// <summary>
/// A start refused for a camera's deadline the clock can't make: its key, the value it was set to, and the shortest
/// and longest waits the clock can make.
/// </summary>
public sealed record CameraDeadlineOutsideLimitsHoles(string Key, TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
