namespace Nagwag.Bench.Checks.Messages.Holes.Replays;

/// <summary>The conversation, how many plays of it are played back, and the file of the run they are of.</summary>
public sealed record ReplayStartsHoles(string Conversation, int Plays, string File);
