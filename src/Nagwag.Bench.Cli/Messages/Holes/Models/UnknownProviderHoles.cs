namespace Nagwag.Bench.Cli.Messages.Holes.Models;

/// <summary>A provider the program hasn't got, and the ones it has.</summary>
public sealed record UnknownProviderHoles(string Provider, string Known);
