namespace Nagwag.Devices.Service.Messages.TimedOut.Holes;

/// <summary>The parts of the overdue call that ended in a failure, and what it threw, cleaned.</summary>
public sealed record OverdueCallFailedHoles(string Parts, string Error);
