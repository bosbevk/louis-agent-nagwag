namespace Nagwag.Bench.Checks.Messages.Holes.Judging.Marks;

/// <summary>An answer by its number, of how many, whose it is, and the right mark it got.</summary>
public sealed record MarkedRightHoles(int Number, int Answers, string Conversation, string Given);
