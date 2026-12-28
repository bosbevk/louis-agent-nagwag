namespace Nagwag.Bench.Cli.Messages.Awake.Holes;

/// <summary>The model's own name, and how many times an hour it is woken at most.</summary>
public sealed record WakingHoles(string Model, string Most);
