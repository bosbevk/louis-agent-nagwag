using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Parked;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Ways;

/// <summary>
/// The cars of a visit that drive, by the person finder's boxes alone: those that no look showed, and which ones a
/// reader may not call parked. It is used with the visit's gate held.
/// </summary>
/// <param name="members">Who and what is in the visit.</param>
internal sealed class PassingCars(IReadOnlyList<RoomMember> members)
{
    /// <summary>The cars no look showed, each with the newest place of it that is known.</summary>
    private readonly Dictionary<RoomMember, BoxPoint> _unseen = [];

    private IReadOnlyList<SeenWay> _driving = [];

    private IReadOnlyList<SeenWay> _stayed = [];

    /// <summary>Takes in the ways as they are known now.</summary>
    public void Take(IReadOnlyList<SeenWay> ways)
    {
        var cars = ways.Where(way => way is { Kind: SpottedKind.Vehicle, CanTell: true }).ToLookup(way =>
            way.Legs[^1].IsStill);
        (_driving, _stayed) = ([.. cars[false]], [.. cars[true]]);
    }

    /// <summary>
    /// The one that stands for this car, which no look showed; none for a person, for a car that never drove, and when
    /// it may be one that the visit has.
    /// </summary>
    public RoomMember? Find(SeenWay way)
    {
        if (way.Kind is not SpottedKind.Vehicle || way.Legs.All(leg => leg.IsStill)) return null;
        if (members.Any(one => one is { Other.Kind: OtherKind.Vehicle, Presence: Presence.Here, Last.Area: { } area } &&
                               way.Points.Any(point => Overlap.AreAlike(point.Area, area))))
            return null;

        var car = _unseen.FirstOrDefault(one => way.Points.Any(point =>
            point.At == one.Value.At && Overlap.AreAlike(point.Area, one.Value.Area))).Key ?? Make(way);
        _unseen[car] = way.Points[^1];
        return car;
    }

    /// <summary>
    /// Where a photo shows this car best: the largest box, and sooner one that no side of the view cuts.
    /// </summary>
    public static BoxPoint FindBest(SeenWay way) => way.Points
        .OrderBy(point => point.IsAtLeft || point.IsAtRight)
        .ThenByDescending(point => point.Area.Width * point.Area.Height).ThenByDescending(point => point.At).First();

    /// <summary>
    /// This reading, in which no car is called parked or standing while its boxes say that it drives. One that only
    /// just came isn't either until its boxes stay.
    /// </summary>
    public StoryReading TakeOutStanding(StoryReading reading)
    {
        var isOnlyOne = reading.Others.Count(other => other.Kind is OtherKind.Vehicle) == 1;
        return reading with
        {
            Others =
            [
                .. reading.Others.Select(other =>
                    IsSaidToStand(other) && !MayStand(other) ? other with { Does = "" } : other)
            ]
        };

        bool MayStand(StoryOther car) => FindIn(_driving, car.Area, isOnlyOne) is null &&
                                         (!car.HasCome || FindIn(_stayed, car.Area, isOnlyOne) is not null);
    }

    /// <summary>The way of the driving car that this step is about; none for anything else.</summary>
    public SeenWay? FindDriving(RoomStep step) =>
        step is { Of.Other.Kind: OtherKind.Vehicle, How.Area: { } area }
            ? _driving.FirstOrDefault(way => way.Points.Any(point =>
                point.At == step.At && Overlap.AreAlike(point.Area, area)))
            : null;

    private static bool IsSaidToStand(StoryOther other) =>
        other.Kind is OtherKind.Vehicle && (DoingWords.IsParked(other.Does) || ParkedWords.Say(other.Does));

    /// <summary>
    /// The way of a car read in this place, which may be where it was some photos ago. With no place it is known only
    /// when there is one car.
    /// </summary>
    private static SeenWay? FindIn(IReadOnlyList<SeenWay> ways, ViewArea? area, bool isOnlyOne) =>
        ways.FirstOrDefault(way => area is null
            ? isOnlyOne
            : way.Points.Any(point => Overlap.AreAlike(point.Area, area)));

    private static RoomMember Make(SeenWay way)
    {
        var first = way.Points[0];
        var name = way.Newest.Name is { Length: > 0 } called ? called : OtherKind.Vehicle.Wire();
        var car = new StoryOther(OtherKind.Vehicle, name, ClothingColour.CannotTell, OtherSize.Large, Like: null,
            IsAnotherOne: true, Sighting.SpotOf(first.Area), first.Area, Does: "")
        { Proof = VehicleProof.Found };
        return new RoomMember(number: null, MemberName.NameOf(car, []), car, Sighting.SightingOf(car), first.At)
        {
            IsOfNoLook = true
        };
    }
}
