using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Testing.Evals;

namespace Nagwag.Bench.Checks.Evals.Replay;

/// <summary>The plays of one conversation that can be played back: all those of a kept run.</summary>
/// <param name="Conversation">The conversation as the eval file has it now.</param>
/// <param name="File">The run's file.</param>
/// <param name="Run">The run, whose recordings go by its name.</param>
public sealed record RecordedPlays(EvalConversation Conversation, string File, EvalRunRecord Run)
{
    /// <summary>The plays, in the order they were played; none when the run never came to this conversation.</summary>
    public IReadOnlyList<EvalPlay> Plays =>
        Run.Conversations.FirstOrDefault(kept => kept.Id == Conversation.Id)?.Plays ?? [];
}
