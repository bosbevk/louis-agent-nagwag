namespace Nagwag.Devices.Service.Messages.Stop.Holes;

/// <summary>The parts of the driver whose stop failed, and what it threw, or its bound running out, cleaned.</summary>
public sealed record DriverStopFailedHoles(string Parts, string Error);
