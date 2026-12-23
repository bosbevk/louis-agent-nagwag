using LouisAgent.SessionStream.Wire.Replies.Approvals;

namespace Nagwag.Bench.Testing.Messages.Holes.Plays;

/// <summary>The call he answered, and what the chat made of his answer.</summary>
public sealed record AnswerNotTakenHoles(string Call, ApprovalAnswerStatus Status);
