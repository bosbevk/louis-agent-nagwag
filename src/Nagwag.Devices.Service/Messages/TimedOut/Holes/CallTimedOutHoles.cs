namespace Nagwag.Devices.Service.Messages.TimedOut.Holes;

/// <summary>The parts of the call walked away from, and the deadline it missed.</summary>
public sealed record CallTimedOutHoles(string Parts, TimeSpan Deadline);
