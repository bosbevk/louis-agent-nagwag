using System.Drawing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>Each plate on the person's picture can be read, and is near whom it is of.</summary>
public sealed class PlateSpotsTests
{
    private static readonly RectangleF Picture = new(0, 0, 200, 100);
    private static readonly SizeF Plate = new(40, 8);

    /// <summary>With room for it a plate is right above its figure, and round the same middle.</summary>
    [Test]
    public void APlate_IsAboveItsFigure()
    {
        var figure = new RectangleF(90, 40, 20, 50);

        var spot = new PlateSpots(Picture, [figure]).Place(figure, Plate);

        Assert.That(spot, Is.EqualTo(new RectangleF(80, 31, 40, 8)));
    }

    /// <summary>At an edge of the picture a plate stays whole.</summary>
    [TestCase(0, 0)]
    [TestCase(190, 0)]
    [TestCase(0, 50)]
    [TestCase(190, 50)]
    public void AtAnEdge_APlateIsWhole(float left, float top)
    {
        var figure = new RectangleF(left, top, 10, 50);

        var spot = new PlateSpots(Picture, [figure]).Place(figure, Plate);

        Assert.That(Picture.Contains(spot), Is.True, spot.ToString());
    }

    /// <summary>However close together people stand, no plate lies over another one.</summary>
    [Test]
    public void OfACrowd_NoPlateLiesOverAnother([Values(2, 4, 6)] int people)
    {
        List<RectangleF> figures =
            [.. Enumerable.Range(0, people).Select(at => new RectangleF(70 + at * 9, 40, 12, 55))];
        var spots = new PlateSpots(Picture, figures);

        List<RectangleF> plates = [.. figures.Select(figure => spots.Place(figure, Plate))];

        for (var one = 0; one < plates.Count; one++)
        {
            for (var other = 0; other < one; other++)
                Assert.That(plates[one].IntersectsWith(plates[other]), Is.False, $"{one} over {other}");
        }
    }
}
