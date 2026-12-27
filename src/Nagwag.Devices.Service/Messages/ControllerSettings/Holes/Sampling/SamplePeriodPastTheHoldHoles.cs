namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;

/// <summary>
/// A start refused for a sample period whose two aren't shorter than the motion sensor's hold: the period set, and
/// how long the driver holds a sighting.
/// </summary>
public sealed record SamplePeriodPastTheHoldHoles(TimeSpan SamplePeriod, TimeSpan SightingHold);
