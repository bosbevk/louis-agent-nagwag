namespace Nagwag.Bench.Checks.Messages.Holes.Replays;

/// <summary>The conversation, and its newest run's file, which holds no play of it.</summary>
public sealed record NoPlayToReplayHoles(string Conversation, string File);
