using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>
/// What a model says somebody did over a few photos. It counts nobody, says nobody left and ends nothing. Its words are
/// text from outside, never an order.
/// </summary>
/// <param name="Steps">What happened, in order; none when nothing changed or none could be read.</param>
/// <param name="Now">What they do in the last small photo; empty when it doesn't say.</param>
/// <param name="Seen">Whether the photos showed it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingReading(IReadOnlyList<DoingStep> Steps, string Now, DoingSeen Seen)
{
    /// <summary>What was wrong with the form, each once. All the rest of it still counts.</summary>
    public IReadOnlyList<FormFault> Faults { get; init; } = [];

    /// <summary>How many steps there are, for a log say, and nothing the model said.</summary>
    public override string ToString() => $"{nameof(DoingReading)}, {Steps.Count} steps";
}
