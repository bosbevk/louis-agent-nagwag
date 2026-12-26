namespace Nagwag.Bench.Checks.Messages.Holes.Replays;

/// <summary>The conversation, its newest run's file, and why that can't be read.</summary>
public sealed record ReplayedRunNotReadHoles(string Conversation, string File, string Reason);
