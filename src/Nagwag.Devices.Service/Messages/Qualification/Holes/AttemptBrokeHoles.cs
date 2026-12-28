namespace Nagwag.Devices.Service.Messages.Qualification.Holes;

/// <summary>The parts of the driver whose qualification broke, and what broke it, cleaned.</summary>
public sealed record AttemptBrokeHoles(string Parts, string Error);
