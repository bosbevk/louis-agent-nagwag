namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>
/// The parts a driver's health check answers for, the one it said isn't fitted or isn't monitored, and which of the
/// two it said, each by its wire name.
/// </summary>
public sealed record HealthCheckAnsweredSetupHoles(string Parts, string Part, string Condition);
