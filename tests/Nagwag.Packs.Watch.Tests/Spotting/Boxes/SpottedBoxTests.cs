using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Spotting.Boxes;

/// <summary>
/// A model's four edges become a box of the view: clipped to it, never dropped for being thin, and refused when they
/// say no box at all.
/// </summary>
public class SpottedBoxTests
{
    /// <summary>How near a share must be to count as the one meant.</summary>
    private const double Near = 1e-9;

    /// <summary>A box that reaches over the edges is cut back to the view.</summary>
    [Test]
    public void ABoxOverTheEdge_IsClipped()
    {
        var box = SpottedBox.FromEdges(SpottedKind.Person, -0.2, 0.5, 1.3, 1.1, 0.75);

        var expected = new SpottedBox(SpottedKind.Person, new ViewArea(0, 0.5, 1, 0.5), 0.75);
        Assert.That(box, Is.EqualTo(expected));
    }

    /// <summary>A thin box is somebody far away: it grows to the shortest side and stays inside the view.</summary>
    [TestCase(0.5, 0.502, 0.496)]
    [TestCase(0.5, 0.5, 0.495)]
    [TestCase(0.997, 1, 0.99)]
    [TestCase(1, 1.2, 0.99)]
    [TestCase(0, 0.003, 0)]
    public void AThinBox_IsWidened_NotDropped(double near, double far, double start)
    {
        var across = SpottedBox.FromEdges(SpottedKind.Person, near, 0.2, far, 0.6, 0.5).Area;
        var down = SpottedBox.FromEdges(SpottedKind.Person, 0.2, near, 0.6, far, 0.5).Area;

        Assert.That(across.Left, Is.EqualTo(start).Within(Near));
        Assert.That(across.Width, Is.EqualTo(ViewArea.ShortestSide).Within(Near));
        Assert.That(down.Top, Is.EqualTo(start).Within(Near));
        Assert.That(down.Height, Is.EqualTo(ViewArea.ShortestSide).Within(Near));
    }

    /// <summary>An edge or a score that isn't a finite number is refused, whichever it is.</summary>
    [TestCase(double.NaN, 0, 1, 1, 0.5, "left")]
    [TestCase(0, double.NaN, 1, 1, 0.5, "top")]
    [TestCase(0, 0, double.PositiveInfinity, 1, 0.5, "right")]
    [TestCase(0, 0, 1, double.NaN, 0.5, "bottom")]
    [TestCase(double.NegativeInfinity, 0, 1, 1, 0.5, "left")]
    [TestCase(0, 0, 1, 1, double.NaN, "score")]
    public void ANumberThatIsntFinite_IsRefused(
        double left, double top, double right, double bottom, double score, string refused) =>
        AssertRefused(left, top, right, bottom, score, refused);

    /// <summary>Edges in the wrong order and a score outside nought to one are refused.</summary>
    [TestCase(0.6, 0.2, 0.4, 0.8, 0.5, "right")]
    [TestCase(0.2, 0.8, 0.4, 0.6, 0.5, "bottom")]
    [TestCase(0.2, 0.2, 0.4, 0.4, 1.01, "score")]
    [TestCase(0.2, 0.2, 0.4, 0.4, -0.01, "score")]
    public void ABackwardBox_OrAScoreOutsideItsRange_IsRefused(
        double left, double top, double right, double bottom, double score, string refused) =>
        AssertRefused(left, top, right, bottom, score, refused);

    /// <summary>A box with no part in the view is refused, not pushed into it.</summary>
    [TestCase(1.1, 0, 1.2, 1, "right")]
    [TestCase(-0.5, 0, -0.1, 1, "right")]
    [TestCase(0, 1.2, 1, 1.4, "bottom")]
    [TestCase(0, -1, 1, -0.5, "bottom")]
    public void ABoxOutsideThePhoto_IsRefused(double left, double top, double right, double bottom, string refused) =>
        AssertRefused(left, top, right, bottom, 0.5, refused);

    /// <summary>No box is made, and the refusal names the number it was refused for.</summary>
    private static void AssertRefused(
        double left, double top, double right, double bottom, double score, string refused) =>
        Assert.That(
            () => SpottedBox.FromEdges(SpottedKind.Person, left, top, right, bottom, score),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo(refused));
}
