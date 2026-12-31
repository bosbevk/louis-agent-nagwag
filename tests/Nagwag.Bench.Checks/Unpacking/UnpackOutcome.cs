namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>How it ended, and the file it was about, if it was about one.</summary>
public sealed record UnpackOutcome(UnpackEnding Ending, string? FileName = null);
