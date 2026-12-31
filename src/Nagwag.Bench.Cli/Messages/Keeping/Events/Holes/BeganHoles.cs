namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;

/// <summary>How an event began, what noticed it, and which models read it and told of it.</summary>
public sealed record BeganHoles(string At, string Sensors, int Photos, string Looking, string Manager);
