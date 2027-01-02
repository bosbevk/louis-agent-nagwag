namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;

/// <summary>The holes of the words for one person who came in an event.</summary>
/// <param name="Who">What they are, what they wear and what they did.</param>
/// <param name="From">When they were first seen.</param>
/// <param name="To">When they were last seen.</param>
public sealed record CameHoles(string Who, string From, string To);
