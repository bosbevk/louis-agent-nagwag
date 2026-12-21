namespace Nagwag.Devices.Service.Messages.HealthSettings.Holes;

/// <summary>The health check's deadline as it was set, and the shortest and longest waits the clock can make.</summary>
public sealed record CheckDeadlineOutsideLimitsHoles(TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
