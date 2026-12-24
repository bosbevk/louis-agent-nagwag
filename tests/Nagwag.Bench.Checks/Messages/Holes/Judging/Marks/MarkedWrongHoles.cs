namespace Nagwag.Bench.Checks.Messages.Holes.Judging.Marks;

/// <summary>An answer by its number, of how many, whose it is, the mark it got and the one it should.</summary>
public sealed record MarkedWrongHoles(int Number, int Answers, string Conversation, string Given, string Wanted);
