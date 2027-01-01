using Nagwag.Packs.Watch.Movements.Story.Room.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>One thing the person is warned of at once.</summary>
/// <param name="Kind">What sort of thing.</param>
/// <param name="Words">What goes with it, a model's words but for how long somebody is there.</param>
/// <param name="Named">What those words name, such as a knife and a hammer; one empty name for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Warning(StepKind Kind, string Words, IReadOnlyList<string> Named)
{
    /// <summary>The same without a word of the model's.</summary>
    public Warning WithoutWords() => Kind is StepKind.StaysLong ? this : this with { Words = "" };
}
