namespace Nagwag.Devices.Service.Messages.Qualification.Holes;

/// <summary>The parts of a camera walked away from, which a trial can bring back, and the deadline missed.</summary>
public sealed record AttemptAbandonedUntilATrialHoles(string Parts, TimeSpan Deadline);
