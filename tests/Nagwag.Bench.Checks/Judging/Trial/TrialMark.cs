using Nagwag.Bench.Checks.Judging.Marks;

namespace Nagwag.Bench.Checks.Judging.Trial;

/// <summary>What the judge made of one answer whose right mark is known.</summary>
/// <param name="Conversation">The conversation in the eval file that its criterion belongs to.</param>
/// <param name="ShouldBeMet">The mark it should get.</param>
/// <param name="Given">The mark the judge gave.</param>
public sealed record TrialMark(string Conversation, bool ShouldBeMet, CriterionMark Given)
{
    /// <summary>Whether the judge gave the other mark. With no mark it wasn't wrong, and wasn't right either.</summary>
    public bool IsWrong() => Given.Met is { } met && met != ShouldBeMet;
}
