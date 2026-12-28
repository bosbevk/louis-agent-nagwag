using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>What a model says one picture shows, and each person in it by themselves.</summary>
/// <param name="Reading">
/// All that a reading says. It counts at least the people listed here, whatever the form's own count was.
/// </param>
/// <param name="Persons">
/// The people from left to right; none when nobody was listed, or the list couldn't be read. That says nothing of
/// whether anybody is there.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LookReading(PictureReading Reading, IReadOnlyList<DescribedPerson> Persons)
{
    /// <summary>How many are listed, for a log say, and nothing of them.</summary>
    public override string ToString() => $"{nameof(LookReading)}, {Persons.Count} listed";
}
