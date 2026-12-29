namespace Nagwag.Bench.Cli.Messages.LinesLog.Holes.Shown;

/// <summary>A line of the watchman's by its kind and its times in UTC, and nothing of what it says.</summary>
public sealed record LineShownHoles(string Kind, string MovementAtUtc, string PhotoAtUtc);
