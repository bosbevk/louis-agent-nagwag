namespace Nagwag.Devices.Service.Messages.HealthSettings.Holes;

/// <summary>The refresh period as it was set, and the shortest and longest waits the device's clock can make.</summary>
public sealed record RefreshPeriodOutsideLimitsHoles(TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
