namespace Nagwag.Spotter.RfDetr;

/// <summary>What a person may set about the spotter, each with its default and held to its range.</summary>
public sealed record RfDetrLimits
{
    private const double LowestBoxScore = 0.3;
    private const double HighestBoxScore = 0.9;
    private const double LowestFaintScore = 0.05;

    /// <summary>Refuses a number outside its range, so no setting lets a box be drawn on less than the floor.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
    public RfDetrLimits(int threads = 4, double boxScore = 0.3, double faintScore = 0.15)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        if (boxScore is not (>= LowestBoxScore and <= HighestBoxScore))
            throw new ArgumentOutOfRangeException(nameof(boxScore));
        if (!(faintScore >= LowestFaintScore && faintScore < boxScore))
            throw new ArgumentOutOfRangeException(nameof(faintScore));

        Threads = threads;
        BoxScore = boxScore;
        FaintScore = faintScore;
    }

    /// <summary>How many threads the model runs on, at least 1.</summary>
    public int Threads { get; }

    /// <summary>The score from which a find is a box, from 0.3 to 0.9.</summary>
    public double BoxScore { get; }

    /// <summary>The score from which a find calls for a closer look, from 0.05 to under the box's.</summary>
    public double FaintScore { get; }
}
