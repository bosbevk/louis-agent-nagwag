namespace Nagwag.Bench.Cli.Messages.Holes.Spotter;

/// <summary>Where the spotter's files were looked for, and what went wrong, whole. It is for the log alone.</summary>
public sealed record SpotterNotMadeHoles(string Folder, string Failure);
