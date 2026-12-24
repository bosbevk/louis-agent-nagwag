namespace Nagwag.Bench.AlertEye.Messages.Holes;

/// <summary>The state the Eye went to when it left its alert, by its name, and how many orders its head got.</summary>
public sealed record LeftAlertHoles(string State, int Orders);
