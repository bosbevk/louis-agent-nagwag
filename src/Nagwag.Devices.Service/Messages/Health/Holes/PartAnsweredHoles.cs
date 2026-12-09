namespace Nagwag.Devices.Service.Messages.Health.Holes;

/// <summary>The part, and the condition its driver now answers, with no reason.</summary>
public sealed record PartAnsweredHoles(string Part, string Condition);
