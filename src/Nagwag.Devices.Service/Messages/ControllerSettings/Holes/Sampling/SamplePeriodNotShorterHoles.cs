namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;

/// <summary>
/// A start refused for a sample period whose two aren't shorter than the corroboration window: the two set.
/// </summary>
public sealed record SamplePeriodNotShorterHoles(TimeSpan SamplePeriod, TimeSpan CorroborationWindow);
