namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>
/// The parts a driver's health check answers for, and the part outside them it reported failed, by wire name.
/// </summary>
public sealed record HealthCheckNamedAnotherPartHoles(string Parts, string Part);
