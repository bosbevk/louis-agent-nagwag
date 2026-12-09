namespace Nagwag.Devices.Service.Messages.Qualification.Holes;

/// <summary>The parts of the abandoned attempt, and what it threw, cleaned.</summary>
public sealed record AbandonedAttemptFailedHoles(string Parts, string Error);
