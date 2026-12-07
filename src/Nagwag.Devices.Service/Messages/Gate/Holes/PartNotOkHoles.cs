namespace Nagwag.Devices.Service.Messages.Gate.Holes;

/// <summary>A part that isn't ok, how it is, and the register's reason why.</summary>
public sealed record PartNotOkHoles(string Part, string Condition, string Reason);
