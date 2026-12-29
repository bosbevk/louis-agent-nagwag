namespace Nagwag.Packs.Watch.Messages.HealthTool.Looking;

/// <summary>When the newest look failed, in the person's own time, and our words for why.</summary>
public sealed record LookFailedHoles(string At, string Reason);
