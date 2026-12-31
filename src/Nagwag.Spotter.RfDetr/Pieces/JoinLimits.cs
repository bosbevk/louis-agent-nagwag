namespace Nagwag.Spotter.RfDetr.Pieces;

/// <summary>When two boxes are one, each number held to the side where nobody is lost.</summary>
public sealed record JoinLimits
{
    /// <summary>Refuses a number outside its range.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
    public JoinLimits(double cutEdge = 0.01, double cutCovered = 0.5, double sameAcrossRuns = 0.5,
        double sameInOneRun = 0.8, double sameAsPerson = 0.8)
    {
        CutEdge = RfDetrRanges.CutEdge.Hold(cutEdge);
        CutCovered = RfDetrRanges.CutCovered.Hold(cutCovered);
        SameAcrossRuns = RfDetrRanges.SameAcrossRuns.Hold(sameAcrossRuns);
        SameInOneRun = RfDetrRanges.SameInOneRun.Hold(sameInOneRun);
        SameAsPerson = RfDetrRanges.SameAsPerson.Hold(sameAsPerson);
    }

    /// <summary>How near a piece's side a box counts as cut by it, as a share of the piece's width.</summary>
    public double CutEdge { get; }

    /// <summary>The share of a cut box that another has to cover more than, before the cut one goes.</summary>
    public double CutCovered { get; }

    /// <summary>The share that makes two of one kind one, when two runs saw them.</summary>
    public double SameAcrossRuns { get; }

    /// <summary>The share it takes within one run, since two people may stand behind each other.</summary>
    public double SameInOneRun { get; }

    /// <summary>The share at which an animal in a person's place is that person.</summary>
    public double SameAsPerson { get; }
}
