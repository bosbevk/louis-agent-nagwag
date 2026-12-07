namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>
/// The parts a driver's health check answers for, the one whose health spoke of the device's setup, and the condition
/// and reason it gave, each by its wire name.
/// </summary>
public sealed record HealthCheckAnsweredSetupHoles(string Parts, string Part, string Condition, string? Reason);
