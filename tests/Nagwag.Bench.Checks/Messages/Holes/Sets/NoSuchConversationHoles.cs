namespace Nagwag.Bench.Checks.Messages.Holes.Sets;

/// <summary>The id that was asked for, and the ones there are.</summary>
public sealed record NoSuchConversationHoles(string Id, string Conversations);
