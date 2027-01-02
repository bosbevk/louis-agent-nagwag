namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Reading;

/// <summary>Which kind of reading it was, how many people it counted and what it said.</summary>
public sealed record ReadingHoles(string Stage, string People, string Said);
