namespace Nagwag.Bench.Checks.Messages.Holes.Judging.Marks;

/// <summary>An answer that got no mark, by its number, of how many, and whose it is.</summary>
public sealed record NotMarkedHoles(int Number, int Answers, string Conversation);
