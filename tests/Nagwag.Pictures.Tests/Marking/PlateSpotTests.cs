using Nagwag.Pictures.Marking;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Marking;

/// <summary>A label's plate stays in the picture, and off the other plates when there is room.</summary>
public sealed class PlateSpotTests
{
    private static readonly SKSizeI Plate = new(100, 40);
    private static readonly SKSizeI Room = new(1000, 600);

    /// <summary>With nothing in the way it stands right above its box.</summary>
    [Test]
    public void APlate_StandsAboveItsBox() =>
        Assert.That(PlateSpot.Find(SKRectI.Create(200, 200, 300, 100), Plate, Room, []),
            Is.EqualTo(SKRectI.Create(200, 160, 100, 40)));

    /// <summary>A box in any corner keeps its plate inside the room, above the strip below it.</summary>
    [TestCase(0, 0)]
    [TestCase(970, 0)]
    [TestCase(0, 570)]
    [TestCase(970, 570)]
    public void APlate_StaysInTheRoom(int left, int top)
    {
        var plate = PlateSpot.Find(SKRectI.Create(left, top, 30, 30), Plate, Room, []);

        Assert.That((plate.Size, SKRectI.Create(Room).Contains(plate)), Is.EqualTo((Plate, true)));
    }

    /// <summary>Five boxes in one place get five plates, none over another.</summary>
    [Test]
    public void Plates_DoNotLieOverEachOther()
    {
        var box = SKRectI.Create(400, 300, 30, 30);
        var taken = new List<SKRectI>();

        for (var at = 0; at < 8; at++) taken.Add(PlateSpot.Find(box, Plate, Room, taken));

        Assert.That((taken.Count(plate => plate.Size == Plate), CountOverlaps(taken)), Is.EqualTo((8, 0)));
    }

    /// <summary>A gap far from the box is used rather than another plate's place.</summary>
    [Test]
    public void TheOnlyFreePlace_IsFound()
    {
        SKRectI[] taken = [SKRectI.Create(0, 0, 200, 40), SKRectI.Create(0, 40, 100, 40)];

        var plate = PlateSpot.Find(SKRectI.Create(10, 10, 40, 40), Plate, new SKSizeI(200, 80), taken);

        Assert.That(plate, Is.EqualTo(SKRectI.Create(100, 40, 100, 40)));
    }

    /// <summary>With no free place at all it still stands in the room.</summary>
    [Test]
    public void WithNoRoomLeft_ThePlateStaysInTheRoom()
    {
        var room = new SKSizeI(100, 40);

        var plate = PlateSpot.Find(SKRectI.Create(0, 0, 40, 40), Plate, room, [SKRectI.Create(room)]);

        Assert.That(plate, Is.EqualTo(SKRectI.Create(room)));
    }

    /// <summary>How many pairs of these lie over each other.</summary>
    private static int CountOverlaps(IReadOnlyList<SKRectI> plates) => plates
        .SelectMany((one, at) => plates.Skip(at + 1).Where(one.IntersectsWith))
        .Count();
}
