namespace Nagwag.Devices.Service.Messages.Health.Holes;

/// <summary>The part, the condition its driver now answers, and why.</summary>
public sealed record PartAnsweredBecauseHoles(string Part, string Condition, string Reason);
