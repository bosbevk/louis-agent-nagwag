namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Reading;

/// <summary>What somebody did, from when to when.</summary>
public sealed record StepHoles(string From, string To, string Who, string Did, string What);
