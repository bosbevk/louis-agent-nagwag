namespace Nagwag.Bench.Cli.Messages.Holes.Servers;

/// <summary>The model asked for, the one that runs in its place, where, and what starts the right one.</summary>
public sealed record ModelServerRunsAnotherHoles(string Model, string Running, string Address, string Command);
