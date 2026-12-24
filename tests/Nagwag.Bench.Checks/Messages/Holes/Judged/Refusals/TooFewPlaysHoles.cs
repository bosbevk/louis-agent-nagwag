namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;

/// <summary>The conversation, how many plays the judge wants, how many there are, and in which file.</summary>
public sealed record TooFewPlaysHoles(string Conversation, int Wanted, int Plays, string File);
