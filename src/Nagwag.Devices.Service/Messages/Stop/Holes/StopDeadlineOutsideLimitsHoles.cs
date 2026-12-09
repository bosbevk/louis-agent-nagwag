namespace Nagwag.Devices.Service.Messages.Stop.Holes;

/// <summary>The stop's deadline as set, and the shortest and longest waits the device's clock can make.</summary>
public sealed record StopDeadlineOutsideLimitsHoles(TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
