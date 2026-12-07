namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>A start refused for a sample period not shorter than the corroboration window: the two set.</summary>
public sealed record SamplePeriodNotShorterHoles(TimeSpan SamplePeriod, TimeSpan CorroborationWindow);
