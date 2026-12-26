using LouisAgent.Evals.Contracts.Transcripts;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Bench.Checks.Judging.Trial.Files;

/// <summary>One answer whose right mark is known, so the judge can be tried on it.</summary>
/// <param name="Conversation">The conversation in the eval file that its criterion belongs to.</param>
/// <param name="Criterion">What the judge is asked, letter for letter as it stands there.</param>
/// <param name="Ask">What the person typed.</param>
/// <param name="Calls">The tools the agent called, in order.</param>
/// <param name="Answer">What the agent said.</param>
/// <param name="Met">The mark it should get.</param>
/// <param name="Why">Why it should, in a line for a person. The judge never reads it.</param>
public sealed record TrialExample(
    string Conversation,
    string Criterion,
    string Ask,
    IReadOnlyList<TrialCall> Calls,
    string Answer,
    bool Met,
    string Why)
{
    /// <summary>What the judge is asked of it.</summary>
    public CriterionAsk ToAsk()
    {
        var calls = Calls.Select(call => new ToolCallTranscript(call.Tool, call.Input, call.Result, call.Failed));
        // How long the turn took isn't known, and the judge doesn't read it.
        var turn = new TurnTranscript(Ask, Answer, [.. calls], TimeSpan.Zero);
        return new CriterionAsk($"{EvalFile.Trial}-{Conversation}", Criterion, [turn]);
    }
}
