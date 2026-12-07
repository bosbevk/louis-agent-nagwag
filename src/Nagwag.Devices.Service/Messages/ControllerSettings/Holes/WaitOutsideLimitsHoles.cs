namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>
/// A start refused for a controller wait the clock can't make: the setting's name, its value as written, and the
/// shortest and longest waits allowed, as written.
/// </summary>
public sealed record WaitOutsideLimitsHoles(string Setting, string Value, string Shortest, string Longest);
