namespace Nagwag.Bench.Testing.Evals.Facts;

/// <summary>
/// One fact about a turn: its name, whether it was met, and what was seen, so a red one explains itself.
/// </summary>
public sealed record FactMark(string Text, bool Met, string Reason);
