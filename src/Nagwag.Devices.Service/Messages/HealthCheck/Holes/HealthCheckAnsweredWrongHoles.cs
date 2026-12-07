namespace Nagwag.Devices.Service.Messages.HealthCheck.Holes;

/// <summary>
/// The parts a driver's health check is for, and the parts its answer was for, each by its wire name.
/// </summary>
public sealed record HealthCheckAnsweredWrongHoles(string Parts, string Answered);
