namespace Nagwag.Devices.Service.Messages.Health.Holes;

/// <summary>A part the register marked down, the code of why, and its driver's words, cleaned for the log.</summary>
public sealed record PartMarkedDownSayingHoles(string Part, string Reason, string Detail);
