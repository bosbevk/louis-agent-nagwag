namespace Nagwag.Bench.Checks.Messages.Holes.Judging;

/// <summary>Which model is about to judge, how hard it thinks, how many answers, and what it may spend.</summary>
public sealed record TrialStartsHoles(string Model, string Thinking, int Answers, string Limit);
