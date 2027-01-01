using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>Neither set of pieces leaves a part of the photo out, or cuts somebody small in two.</summary>
public sealed class LookPiecesTests
{
    private static readonly LookPieces[] Sets = [LookPieces.ForTheProcessor, LookPieces.ForTheCard];

    /// <summary>
    /// Somebody ten metres off is at most four hundredths of the view wide. Wherever they stand, on a seam too, one
    /// piece has them whole and not at its cut side.
    /// </summary>
    [TestCaseSource(nameof(Sets))]
    public void SomebodyOnASeam_IsWholeInOnePiece(object set)
    {
        const double wide = 0.04;
        var edge = new JoinLimits().CutEdge;
        var pieces = ((LookPieces)set).All.Skip(1).ToList();

        for (var left = 0.0; left <= 1 - wide; left += 0.001)
            Assert.That(pieces.Any(piece => IsWhole(left, piece.Left, piece.Left + piece.Width, edge * piece.Width)),
                Is.True, $"at {left:0.000}");

        static bool IsWhole(double left, double from, double to, double edge) =>
            (from <= 0 || left > from + edge) && (to >= 1 || left + wide < to - edge);
    }

    /// <summary>The whole view comes first, then two halves or five thirds, each as high as the photo.</summary>
    [Test]
    public void ThePieces_AreTwoOrFive_AfterTheWholeView()
    {
        Assert.That(LookPieces.ForTheProcessor.All.Select(piece => (piece.Left, piece.Width)),
            Is.EqualTo(new[] { (0, 1), (0, 0.55), (0.45, 0.55) }));
        Assert.That(LookPieces.ForTheCard.All.Select(piece => (Math.Round(piece.Left, 3), Math.Round(piece.Width, 3))),
            Is.EqualTo(new[] { (0, 1), (0, 0.333), (0.167, 0.333), (0.333, 0.333), (0.5, 0.333), (0.667, 0.333) }));
        Assert.That(Sets.SelectMany(set => set.All).Select(piece => (piece.Top, piece.Height)),
            Is.All.EqualTo((0.0, 1.0)));
    }

    /// <summary>More pieces can speak for somebody smaller: 1.4% of the view wide, against 2.3% with two.</summary>
    [Test]
    public void TheNarrowestSomebody_IsSmallerWithFivePieces() =>
        Assert.That(Sets.Select(set => Math.Round(set.Looked.Min(place => place.LeastWidth), 3)),
            Is.EqualTo(new[] { 0.023, 0.014 }));
}
