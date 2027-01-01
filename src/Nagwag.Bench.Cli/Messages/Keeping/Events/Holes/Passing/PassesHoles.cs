namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Passing;

/// <summary>All passes of an event: how many, what ends one, how many people at once, and each.</summary>
public sealed record PassesHoles(int Count, int Seconds, string People, string Passes);
