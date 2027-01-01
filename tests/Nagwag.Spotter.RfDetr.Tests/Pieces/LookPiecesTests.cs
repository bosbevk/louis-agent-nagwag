using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>The three pieces leave no part of the photo out, and cut nobody small in two.</summary>
public sealed class LookPiecesTests
{
    /// <summary>
    /// Somebody ten metres off is at most four hundredths of the view wide. Wherever they stand, on a seam too, one
    /// piece has them whole and not at its cut side.
    /// </summary>
    [Test]
    public void SomebodyOnASeam_IsWholeInOnePiece()
    {
        const double wide = 0.04;
        var edge = new JoinLimits().CutEdge;
        var pieces = LookPieces.All.Skip(1).ToList();

        for (var left = 0.0; left <= 1 - wide; left += 0.001)
            Assert.That(pieces.Any(piece => IsWhole(left, piece.Left, piece.Left + piece.Width, edge * piece.Width)),
                Is.True, $"at {left:0.000}");

        static bool IsWhole(double left, double from, double to, double edge) =>
            (from <= 0 || left > from + edge) && (to >= 1 || left + wide < to - edge);
    }

    /// <summary>The whole view comes first, and each piece is as high as the photo and inside it.</summary>
    [Test]
    public void ThePieces_AreThree_AfterTheWholeView()
    {
        Assert.That(LookPieces.All.Select(piece => (piece.Left, piece.Width)),
            Is.EqualTo(new[] { (0, 1), (0, 0.4), (0.3, 0.4), (0.6, 0.4) }));
        Assert.That(LookPieces.All.Select(piece => (piece.Top, piece.Height)), Is.All.EqualTo((0.0, 1.0)));
    }
}
