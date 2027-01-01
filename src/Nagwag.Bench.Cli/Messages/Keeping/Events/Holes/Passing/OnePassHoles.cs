namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Passing;

/// <summary>One pass: its number, when it was, which way it went, and where it began and ended.</summary>
public sealed record OnePassHoles(int Number, string From, string Until, string Way, string First, string Last);
