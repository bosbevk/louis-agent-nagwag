namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>A start refused for Recovery's observe time not shorter than its clear period: the two set.</summary>
public sealed record ObserveTimeNotShorterHoles(TimeSpan ObserveTime, TimeSpan ClearPeriod);
