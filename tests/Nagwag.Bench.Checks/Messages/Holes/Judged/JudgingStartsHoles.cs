namespace Nagwag.Bench.Checks.Messages.Holes.Judged;

/// <summary>Which model is about to judge, how hard it thinks, which plays from which file, and its limit.</summary>
public sealed record JudgingStartsHoles(
    string Model,
    string Thinking,
    int Plays,
    string Conversation,
    string File,
    string Limit);
