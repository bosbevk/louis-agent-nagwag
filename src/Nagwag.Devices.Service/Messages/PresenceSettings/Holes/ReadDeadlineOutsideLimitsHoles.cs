namespace Nagwag.Devices.Service.Messages.PresenceSettings.Holes;

/// <summary>
/// The presence read's deadline as it was set, and the shortest and longest waits the clock can make.
/// </summary>
public sealed record ReadDeadlineOutsideLimitsHoles(TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
