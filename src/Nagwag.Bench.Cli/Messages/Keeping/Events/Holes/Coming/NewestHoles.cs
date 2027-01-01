namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;

/// <summary>The holes of the words for a list that leaves out the oldest events.</summary>
/// <param name="Events">The newest events, in the order they happened.</param>
/// <param name="More">How many came before those.</param>
public sealed record NewestHoles(string Events, int More);
