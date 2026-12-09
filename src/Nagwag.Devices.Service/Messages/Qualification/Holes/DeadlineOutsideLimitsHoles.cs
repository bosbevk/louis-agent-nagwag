namespace Nagwag.Devices.Service.Messages.Qualification.Holes;

/// <summary>The deadline as it was set, and the shortest and longest waits the device's clock can make.</summary>
public sealed record DeadlineOutsideLimitsHoles(TimeSpan Value, TimeSpan Shortest, TimeSpan Longest);
