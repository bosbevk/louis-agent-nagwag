namespace Nagwag.Bench.Checks.Messages.Holes;

/// <summary>What a run is about to do: which model, which conversation, how often, and what it may spend.</summary>
public sealed record StartingHoles(string Model, string Conversation, int Plays, string Limit);
