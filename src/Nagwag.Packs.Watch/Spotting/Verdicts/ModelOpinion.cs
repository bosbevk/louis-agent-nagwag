using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Counting;

namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>What a model says of people in one answer.</summary>
/// <param name="Said">What it comes to.</param>
/// <param name="People">How many people it counts, or lists when those are more.</param>
/// <param name="Beside">What it said beside that count.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ModelOpinion(ModelSaid Said, int People, SecondOpinion Beside)
{
    /// <summary>That of a model that gave no answer, which is never that nobody is there.</summary>
    public static ModelOpinion NoAnswer { get; } = new(ModelSaid.CannotTell, 0, SecondOpinion.None);

    /// <summary>The opinion in a look.</summary>
    public static ModelOpinion Of(StoryReading reading) =>
        Of(reading.Count, reading.Persons.Count,
            reading.WritingToYou ? reading.WithoutWords().Opinion : reading.Opinion);

    /// <summary>The opinion of one that was asked only who is there.</summary>
    public static ModelOpinion Of(CountReading reading) => Of(reading.Count, listed: 0,
        new SecondOpinion(reading.CloseUps, Somebody: null, reading.What));

    /// <summary>The opinion on a few photos.</summary>
    public static ModelOpinion Of(DoingReading reading) => Of(reading.Count, listed: 0, reading.Opinion);

    /// <summary>
    /// Weighs the count against the rest. That a close-up shows an animal or a thing says nothing against people, since
    /// such labels alone can't be trusted.
    /// </summary>
    private static ModelOpinion Of(int? count, int listed, SecondOpinion beside)
    {
        var most = Math.Max(count ?? 0, listed);
        var seesOne = listed > 0 || beside.Somebody is SomebodySeen.Yes || beside.CloseUps.Contains(CloseUpSeen.Person);
        var doubtsAny = beside.Somebody is SomebodySeen.No or SomebodySeen.CannotTell;
        var said = count switch
        {
            0 when seesOne => ModelSaid.Mismatch,
            _ when most > 0 => doubtsAny ? ModelSaid.Mismatch : ModelSaid.Person,
            0 when !doubtsAny || beside.Somebody is SomebodySeen.No => ModelSaid.Nobody,
            _ => ModelSaid.CannotTell
        };
        return new ModelOpinion(said, most, beside);
    }
}
