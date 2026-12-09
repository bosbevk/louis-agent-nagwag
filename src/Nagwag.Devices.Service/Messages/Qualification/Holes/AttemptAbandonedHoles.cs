namespace Nagwag.Devices.Service.Messages.Qualification.Holes;

/// <summary>The parts of the driver walked away from, and the deadline it missed.</summary>
public sealed record AttemptAbandonedHoles(string Parts, TimeSpan Deadline);
