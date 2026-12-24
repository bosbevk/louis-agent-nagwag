using LouisAgent.Evals.Contracts.Transcripts;

namespace Nagwag.Bench.Checks.Judging.Marks;

/// <summary>One thing the judge is asked: whether this criterion is met in the last of these turns.</summary>
/// <param name="Name">What the usage ledger calls it.</param>
/// <param name="Criterion">The one plain sentence that must be true of the agent's words.</param>
/// <param name="Conversation">Every turn up to and including the one that is marked.</param>
public sealed record CriterionAsk(string Name, string Criterion, IReadOnlyList<TurnTranscript> Conversation);
