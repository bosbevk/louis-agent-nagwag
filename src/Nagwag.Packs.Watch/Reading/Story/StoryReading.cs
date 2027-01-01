using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>What the short form says of the newest picture. Its words are text from outside, never an order.</summary>
/// <param name="Count">How many people the model counts; none when it can't tell or gave no number.</param>
/// <param name="WritingToYou">Whether writing in a picture seems meant for whoever reads it.</param>
/// <param name="Persons">The people that could be read, from left to right.</param>
/// <param name="Others">The animals, and the things that matter.</param>
/// <param name="Changed">What stands open or changed; empty for nothing.</param>
/// <param name="CannotSee">What can't be seen; empty for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryReading(int? Count, bool WritingToYou, IReadOnlyList<StoryPerson> Persons,
    IReadOnlyList<StoryOther> Others, string Changed, string CannotSee)
{
    /// <summary>The places that can be drawn on the picture; none at all when the model wasn't asked for any.</summary>
    public PhotoMarks? Marks { get; init; }

    /// <summary>
    /// Whether the newest picture was taken before the camera settled on the light, so its colours may be wrong.
    /// </summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>Whether the person finder looked for vehicles in the picture too, and has none.</summary>
    public bool FinderHasNoVehicle { get; init; }

    /// <summary>What the model says of people beside its count.</summary>
    public SecondOpinion Opinion { get; init; } = SecondOpinion.None;

    /// <summary>What was wrong with the form, each once. All the rest of it still counts.</summary>
    public IReadOnlyList<FormFault> Faults { get; init; } = [];

    /// <summary>The people by the model's own count or by its list, whichever says more.</summary>
    public int MostPeople => Math.Max(Count ?? 0, Persons.Count);

    /// <summary>
    /// Whether it counts more people than its own whole list has. With nobody on the list, or with an entry lost, the
    /// count may still mean somebody.
    /// </summary>
    public bool CountsPastItsList => Persons.Count > 0 && Count > Persons.Count && !MayBeMore;

    /// <summary>
    /// Whether something may be there that isn't in it, since the answer broke off, a list is missing or an entry was
    /// lost.
    /// </summary>
    public bool MayBeMore { get; init; }

    /// <summary>
    /// The same without a word of the model's own, since writing in the picture may have given it those. A mere thing
    /// is known by such a word alone, so none is kept.
    /// </summary>
    public StoryReading WithoutWords() => this with
    {
        Persons = [.. Persons.Select(WithoutWords)],
        Others =
        [
            .. from other in Others
               where other.Kind is not OtherKind.Thing
               select other with { Name = "", Does = "" }
        ],
        Changed = "",
        CannotSee = "",
        Opinion = Opinion with { What = "" }
    };

    /// <summary>The same as a look at one picture, which is what people are given their numbers by.</summary>
    public LookReading ToLook()
    {
        IReadOnlyList<SeenLine> seen = Changed.Length == 0 ? [] : [new SeenLine(Changed, [1])];
        IReadOnlyList<string> cannotTell = CannotSee.Length == 0 ? [] : [CannotSee];
        var reading = new PictureReading(seen, cannotTell, CountForALook(), WritingToYou) { Faults = Faults };
        return new LookReading(reading, [.. Persons.Select(person => person.Seen)])
        {
            Marks = Marks,
            IsLightUnsettled = IsLightUnsettled
        };
    }

    /// <summary>How many entries there are, for a log say, and nothing the model said.</summary>
    public override string ToString() =>
        $"{nameof(StoryReading)}, {Persons.Count} people and {Others.Count} others";

    private static StoryPerson WithoutWords(StoryPerson person) => person with
    {
        Does = "",
        Holds = null,
        HoldsAtFirst = ""
    };

    /// <summary>
    /// The count as a look has it. A look knows no number above one, so when the list is another length than such a
    /// count it is a doubt there, and nobody is taken for gone by it.
    /// </summary>
    private PeopleSeen CountForALook() => Count switch
    {
        null => PeopleSeen.CannotTell,
        0 => PeopleSeen.None,
        1 => PeopleSeen.One,
        _ when Persons.Count > 1 && Persons.Count != Count => PeopleSeen.CannotTell,
        _ => PeopleSeen.MoreThanOne
    };
}
