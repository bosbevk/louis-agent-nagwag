namespace Nagwag.Bench.Checks.Messages.Holes.Sets;

/// <summary>
/// A conversation, how many of its plays went right, how many were measured, and how many were planned.
/// </summary>
public sealed record ConversationOutcomeHoles(string Conversation, int Right, int Measured, int Plays);
