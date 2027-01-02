using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>
/// The person finder's boxes for the people a model described. A detector draws round somebody, where a model only
/// guesses, so its box counts wherever the two differ.
/// </summary>
/// <param name="boxes">Where the finder has somebody.</param>
internal sealed class FoundPlaces(IReadOnlyList<ViewArea> boxes)
{
    private readonly List<ViewArea> _left = [.. boxes];

    /// <summary>The boxes nobody was given yet.</summary>
    public IReadOnlyList<ViewArea> Left => _left;

    /// <summary>These people, each in the box that lies where the model has them, as far as there is one.</summary>
    public IReadOnlyList<StoryPerson> PlaceAlike(IReadOnlyList<StoryPerson> persons)
    {
        List<StoryPerson> placed = [];
        foreach (var person in persons)
        {
            var alike = _left.Where(box => person.Area is { } area && Overlap.AreAlike(area, box)).ToList();
            var best = alike.MaxBy(box => Overlap.CountShare(person.Area!, box));
            placed.Add(best is null ? person : Take(person, best, isOnlyTheirs: true));
        }

        return placed;
    }

    /// <summary>
    /// The same for people who are sure. Whoever the model has elsewhere gets the box that is nearest across the photo,
    /// but never one that is nearer to somebody else it described.
    /// </summary>
    /// <param name="persons">The sure ones.</param>
    /// <param name="others">Everybody else it described.</param>
    public IReadOnlyList<StoryPerson> PlaceAll(IReadOnlyList<StoryPerson> persons, IReadOnlyList<StoryPerson> others)
    {
        List<StoryPerson> placed = [];
        foreach (var person in PlaceAlike(persons))
        {
            var box = person.IsInABox
                ? null
                : _left.Where(one => others.All(other => CountGap(one, person) <= CountGap(one, other)))
                    .MinBy(one => CountGap(one, person));
            placed.Add(box is null ? person : Take(person, box, IsOnlyFor(person, box, [.. persons, .. others])));
        }

        return placed;
    }

    /// <summary>
    /// Whether nobody else can be in this box: it is the only one for the only person, or it lies in the third of the
    /// photo where the model has them and nobody else, and the finder has no other.
    /// </summary>
    private bool IsOnlyFor(StoryPerson person, ViewArea box, IReadOnlyList<StoryPerson> everybody)
    {
        if (boxes.Count == 1 && everybody.Count == 1) return true;

        var spot = Sighting.SpotOf(box);
        return person.Spot == spot && everybody.Count(one => one.Spot == spot) == 1 &&
               everybody.All(one => one.Spot is not StorySpot.CannotTell) &&
               boxes.Count(one => Sighting.SpotOf(one) == spot) == 1;
    }

    private StoryPerson Take(StoryPerson person, ViewArea box, bool isOnlyTheirs)
    {
        _left.Remove(box);
        return person with
        {
            Area = box,
            Spot = Sighting.SpotOf(box),
            IsInABox = true,
            HasOwnBox = isOnlyTheirs
        };
    }

    /// <summary>How far apart a box and somebody are across the photo.</summary>
    private static double CountGap(ViewArea box, StoryPerson person) => Math.Abs(MiddleOf(box) - MiddleOf(person));

    private static double MiddleOf(ViewArea area) => area.Left + (area.Width / 2);

    /// <summary>Where across the photo the model has them, from 0 to 1.</summary>
    private static double MiddleOf(StoryPerson person) => person switch
    {
        { Area: { } area } => MiddleOf(area),
        { Spot: StorySpot.Left } => 1.0 / 6,
        { Spot: StorySpot.Right } => 5.0 / 6,
        _ => 0.5
    };
}
