namespace Nagwag.Packs.Watch.Messages.HealthTool.Holes;

/// <summary>The limits the Eye itself gives for a chip, in °C, written the same on every computer.</summary>
public sealed record ChipLimitsHoles(string WarmFrom, string StopFrom);
