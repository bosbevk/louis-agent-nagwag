namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;

/// <summary>The conversation that was asked for, and the ones the judge is asked something about.</summary>
public sealed record NothingToJudgeHoles(string Conversation, string Conversations);
