namespace Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;

/// <summary>The holes of the shortest words for an event.</summary>
/// <param name="At">When it began, with its day when that isn't today.</param>
/// <param name="Who">Who and what came.</param>
public sealed record CameAtHoles(string At, string Who);
