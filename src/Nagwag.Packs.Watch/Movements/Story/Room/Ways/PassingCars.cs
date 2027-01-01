using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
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

    /// <summary>Takes in the ways as they are known now.</summary>
    public void Take(IReadOnlyList<SeenWay> ways) => _driving =
        [.. ways.Where(way => way is { Kind: SpottedKind.Vehicle, Legs: [.., { IsStill: false }] })];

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

    /// <summary>This reading, in which no car is called parked while its boxes say that it drives.</summary>
    public StoryReading TakeOutParked(StoryReading reading)
    {
        if (_driving.Count == 0) return reading;

        var isOnlyOne = reading.Others.Count(other => other.Kind is OtherKind.Vehicle) == 1;
        return reading with
        {
            Others =
            [
                .. reading.Others.Select(other => other.Kind is OtherKind.Vehicle && DoingWords.IsParked(other.Does) &&
                                                  Drives(other.Area, isOnlyOne)
                    ? other with { Does = "" }
                    : other)
            ]
        };
    }

    /// <summary>Whether a car read in this place drives. With no place it does only when there is one car.</summary>
    private bool Drives(ViewArea? area, bool isOnlyOne) => area is null
        ? isOnlyOne
        : _driving.Any(way => Overlap.AreAlike(way.Points[^1].Area, area));

    private static RoomMember Make(SeenWay way)
    {
        var first = way.Points[0];
        var name = way.Newest.Name is { Length: > 0 } called ? called : OtherKind.Vehicle.Wire();
        var car = new StoryOther(OtherKind.Vehicle, name, ClothingColour.CannotTell, OtherSize.Large, Like: null,
            IsAnotherOne: true, Sighting.SpotOf(first.Area), first.Area, Does: "")
        { Proof = VehicleProof.Found };
        return new RoomMember(number: null, MemberName.NameOf(car, []), car, Sighting.SightingOf(car), first.At);
    }
}
