namespace Nagwag.Bench.Cli.Messages.Holes.Servers;

/// <summary>A model no server says it runs: its name, where it was looked for, and what starts it.</summary>
public sealed record ModelServerSilentHoles(string Model, string Address, string Command);
