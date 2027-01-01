using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Spotting.Boxes;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Moves.Ways.BoxesOnPhotos;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>A parked vehicle stays, whatever its box does, and one that drives has its way.</summary>
public sealed class VehicleWaysTests
{
    /// <summary>A box that trembles on every side, and one that jumps on a single photo, also the last.</summary>
    [TestCase(-1)]
    [TestCase(3)]
    [TestCase(7)]
    public void AParkedCar_Stays(int jumpsAt)
    {
        var way = SeenWays.Find(InARow(8, photo =>
        [
            photo == jumpsAt
                ? Car(62, 76, 27, 44)
                : Car(50 + photo % 3, 70 + photo % 2, 20 + photo % 2, 30 + photo % 3)
        ])).Single();

        Assert.That((way.Kind, way.HasStayed), Is.EqualTo((SpottedKind.Vehicle, true)));
    }

    /// <summary>Somebody who walks past a parked car hides one side of it, and only they go anywhere.</summary>
    [Test]
    public void SomebodyPassingAParkedCar_MovesAlone()
    {
        // The car lies from 35 to 65, and what is in view of it begins where the walker ends.
        var told = Tell(InARow(10, photo =>
        {
            var walker = 10 + 5 * photo;
            var left = Math.Clamp(walker + 4, 35, 50);
            return [Car((left + 65) / 2.0, width: 65 - left), Person(walker)];
        }));

        Assert.That(told, Is.EquivalentTo(new[] { "still", "Right" }));
    }

    /// <summary>Cars parked side by side with boxes over each other both stay.</summary>
    [Test]
    public void CarsParkedCloseTogether_BothStay() => Assert.That(
        Tell(InARow(6, photo => [Car(40 + photo % 2), Car(55 - photo % 2)])), Is.EqualTo(new[] { "still", "still" }));

    /// <summary>A car that drives past, and one that comes nearer.</summary>
    [Test]
    public void ACarThatDrives_HasItsWay() => Assert.That(
        (Tell(InARow(6, photo => [Car(20 + 11 * photo)])).Single(),
            Tell(InARow(6, photo => [Car(50, 60 + 3 * photo, 15 + 3 * photo, 20 + 5 * photo)])).Single()),
        Is.EqualTo(("Right", "Nearer")));

    /// <summary>
    /// While the view's side still cuts a car, it may be driving in or be a parked one somebody steps away from. So
    /// that isn't told, and it is once the car is in.
    /// </summary>
    [Test]
    public void ACarAtTheEdge_IsToldOnceItIsIn()
    {
        var photos = InARow(8, photo => [Car(-9 + 8 * photo)]);

        Assert.That((Tell(photos.Take(4)).Single(), Tell(photos).Single()), Is.EqualTo(("?", "Right")));
    }
}
