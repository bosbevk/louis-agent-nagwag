namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;

/// <summary>The holes of a line that lists everybody who came in an event.</summary>
/// <param name="Count">How many they are.</param>
/// <param name="People">They, each with when they were seen.</param>
public sealed record EverybodyHoles(int Count, string People);
