namespace Nagwag.Devices.Service.Messages.Qualification.Holes.LeftOut;

/// <summary>The sensors walked away from, which a health check can bring back, and the deadline missed.</summary>
public sealed record AttemptAbandonedUntilSeenWellHoles(string Parts, TimeSpan Deadline);
