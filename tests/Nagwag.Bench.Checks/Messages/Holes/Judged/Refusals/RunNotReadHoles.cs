namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;

/// <summary>The conversation, its newest run's file, and why that can't be read.</summary>
public sealed record RunNotReadHoles(string Conversation, string File, string Reason);
