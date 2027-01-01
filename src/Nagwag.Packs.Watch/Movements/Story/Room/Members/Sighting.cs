using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>How one of a visit was in one look. The words are a model's.</summary>
/// <param name="Spot">Where across the picture.</param>
/// <param name="Area">The place itself; none when none was given.</param>
/// <param name="Posture">How they hold themselves; that it can't tell for whatever has no posture.</param>
/// <param name="Does">What they do; empty for nothing.</param>
/// <param name="Holds">What they hold; empty for nothing, and none when nobody can tell.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Sighting(StorySpot Spot, ViewArea? Area, PersonPosture Posture, string Does, string? Holds)
{
    /// <summary>How much two places may share and still be two. Two boxes round one who sits share more.</summary>
    private const double MostSharedOfTwo = 0.3;

    /// <summary>How many readings in a row it takes before a face counts as covered.</summary>
    private const int ReadingsOfACover = 2;

    /// <summary>What a person looks like, in fixed choices; none for an animal or a thing.</summary>
    public PersonLooks? Looks { get; init; }

    /// <summary>Whether the camera hadn't settled on the light, so their colours may be wrong.</summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>Their hair, what is on their face and how old they look.</summary>
    public PersonDetails Details { get; init; } = PersonDetails.NotSeen;

    /// <summary>What the whole photo showed them hold, where a close-up of them says otherwise; else empty.</summary>
    public string HoldsAtFirst { get; init; } = "";

    /// <summary>Whether what they hold is as an earlier look had it, since this one can't tell.</summary>
    public bool HoldsAsBefore { get; init; }

    /// <summary>Whether a warning says the rest of it, so less stands here than was seen.</summary>
    public bool IsPartTold { get; init; }

    /// <summary>Whether the place is a box the person finder drew, and no model's guess.</summary>
    public bool IsInABox { get; init; }

    /// <summary>
    /// Whether the person finder should have drawn a box and gave none, so only a model says where they are.
    /// </summary>
    public bool IsGuessed { get; init; }

    /// <summary>What bears out that it is a vehicle; it says nothing of anything else.</summary>
    public VehicleProof Proof { get; init; }

    /// <summary>Whether it is a vehicle that came where none was before.</summary>
    public bool HasCome { get; init; }

    /// <summary>The looks that others may be held against; none in a light that hadn't settled.</summary>
    public PersonLooks? SureLooks => IsLightUnsettled ? null : Looks;

    /// <summary>Which third of the picture the middle of this place is in.</summary>
    public static StorySpot SpotOf(ViewArea area) => (area.Left + (area.Width / 2)) switch
    {
        < 1.0 / 3 => StorySpot.Left,
        > 2.0 / 3 => StorySpot.Right,
        _ => StorySpot.Middle
    };

    /// <summary>How a person was.</summary>
    /// <param name="person">What the reader said of them.</param>
    /// <param name="isLightUnsettled">Whether the camera hadn't settled on the light.</param>
    /// <param name="hasAFinder">Whether a person finder was to look at the photo.</param>
    public static Sighting SightingOf(StoryPerson person, bool isLightUnsettled = false, bool hasAFinder = false) =>
        new(person.Spot, person.Area, person.Posture, person.Does, person.Holds)
        {
            Looks = person.Seen.Looks,
            IsLightUnsettled = isLightUnsettled,
            Details = person.Details,
            HoldsAtFirst = person.HoldsAtFirst,
            IsInABox = person.IsInABox,
            IsGuessed = hasAFinder && !person.IsInABox
        };

    /// <summary>How an animal or a thing was.</summary>
    public static Sighting SightingOf(StoryOther other) =>
        new(other.Spot, other.Area, PersonPosture.CannotTell, other.Does, Holds: null)
        {
            Proof = other.Proof,
            HasCome = other.HasCome
        };

    /// <summary>
    /// Whether this is another place than before. One at the border of two spots is read as either, so where both
    /// looks gave a place, the places decide. What is only guessed moves nobody.
    /// </summary>
    public bool IsElsewhere(Sighting before) =>
        !IsGuessed && Spot is not StorySpot.CannotTell &&
        before.Spot is not StorySpot.CannotTell && Spot != before.Spot &&
        !(Area is { } now && before.Area is { } then && Overlap.CountShare(now, then) > MostSharedOfTwo);

    /// <summary>
    /// This one, with what it can't tell as it was before, and in the box of before when its place is only guessed.
    /// What somebody did then is no word of what they do now.
    /// </summary>
    public Sighting FillFrom(Sighting before) => this with
    {
        Spot = Spot is StorySpot.CannotTell || KeepsTheBoxOf(before) ? before.Spot : Spot,
        Area = KeepsTheBoxOf(before) ? before.Area : Area ?? before.Area,
        IsInABox = Area is null || KeepsTheBoxOf(before) ? before.IsInABox : IsInABox,
        Posture = Posture is PersonPosture.CannotTell ? before.Posture : Posture,
        Holds = Holds ?? before.Holds,
        HoldsAsBefore = Holds is null,
        Details = Details.FillFrom(before.Details)
    };

    /// <summary>How many readings in a row called their face covered, this one after so many before it.</summary>
    public int CountCovered(int before) => Details.Face is FaceKind.CoveredFace ? before + 1 : 0;

    /// <summary>
    /// This one, whose face is covered only when enough readings in a row said so, since one alone is often wrong.
    /// </summary>
    public Sighting WithSureFace(int coveredInARow) =>
        coveredInARow >= ReadingsOfACover ? this : this with { Details = Details.WithoutACover() };

    /// <summary>Whether their place is only guessed now, where the person finder drew a box before.</summary>
    private bool KeepsTheBoxOf(Sighting before) => IsGuessed && before.IsInABox;
}
