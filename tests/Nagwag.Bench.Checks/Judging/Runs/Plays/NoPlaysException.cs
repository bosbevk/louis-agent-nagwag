namespace Nagwag.Bench.Checks.Judging.Runs.Plays;

/// <summary>There are no plays the judge can mark, and why, in words for the person.</summary>
public sealed class NoPlaysException(string message, Exception? inner = null) : Exception(message, inner);
