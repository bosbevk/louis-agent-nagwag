using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>What a model says one picture shows, and each person in it by themselves.</summary>
/// <param name="Reading">All that a reading says, with the form's own count of people.</param>
/// <param name="Persons">
/// The people from left to right; none when nobody was listed, or the list couldn't be read. That says nothing of
/// whether anybody is there.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LookReading(PictureReading Reading, IReadOnlyList<DescribedPerson> Persons)
{
    /// <summary>
    /// The places in the picture that passed our checks; none at all when the model wasn't asked for any.
    /// </summary>
    public PhotoMarks? Marks { get; init; }

    /// <summary>
    /// Whether the picture was taken before the camera settled on the light, so its colours say nothing against
    /// anybody.
    /// </summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>The people it shows by the form's own count or by the list, whichever says more.</summary>
    public PeopleSeen MostPeople => CountMost(Reading.People, Persons.Count);

    /// <summary>
    /// The larger of a form's own count and how many its list has. It is only for whether anybody is told of: whatever
    /// keeps something from the person goes by the form's own count.
    /// </summary>
    public static PeopleSeen CountMost(PeopleSeen counted, int listed) => (listed, counted) switch
    {
        (0, _) or (1, PeopleSeen.MoreThanOne) => counted,
        (1, _) => PeopleSeen.One,
        _ => PeopleSeen.MoreThanOne
    };

    /// <summary>How many are listed, for a log say, and nothing of them.</summary>
    public override string ToString() => $"{nameof(LookReading)}, {Persons.Count} listed";
}
