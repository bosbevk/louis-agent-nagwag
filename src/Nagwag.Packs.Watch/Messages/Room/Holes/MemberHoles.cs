namespace Nagwag.Packs.Watch.Messages.Room.Holes;

/// <summary>One of a visit: their name, whether they are there, and when they were first and last seen.</summary>
public sealed record MemberHoles(string Who, string Presence, string Since, string LastSeen);
