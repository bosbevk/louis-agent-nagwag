using Nagwag.Packs.Watch.Reading.Doing.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>One thing that happened between the small photos.</summary>
/// <param name="Who">Who did it.</param>
/// <param name="Kind">What they did.</param>
/// <param name="From">The number of the photo it starts in.</param>
/// <param name="To">The number of the photo it is done in.</param>
/// <param name="What">What it is about, in the model's words, which are text from outside; empty for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingStep(DoingWho Who, DoingKind Kind, long From, long To, string What)
{
    /// <summary>That it is a step, for a log say, and nothing the model said.</summary>
    public override string ToString() => nameof(DoingStep);
}
