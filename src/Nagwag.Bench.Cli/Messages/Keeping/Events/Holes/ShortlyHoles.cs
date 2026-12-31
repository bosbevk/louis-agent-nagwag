namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;

/// <summary>An event in one line: its name, its end, and how much was kept, read and seen.</summary>
public sealed record ShortlyHoles(string Name, string Until, int Photos, int Read, string People);
