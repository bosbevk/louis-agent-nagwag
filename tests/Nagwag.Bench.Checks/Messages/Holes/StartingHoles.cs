namespace Nagwag.Bench.Checks.Messages.Holes;

/// <summary>
/// What a run is about to do: which model, whose, how hard it thinks, how many conversations, how many plays in all,
/// and what it may spend.
/// </summary>
public sealed record StartingHoles(
    string? Model,
    string? Provider,
    string? Thinking,
    int Conversations,
    int Plays,
    string Limit);
