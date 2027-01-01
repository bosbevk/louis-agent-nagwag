using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Things;

namespace Nagwag.Spotter.RfDetr;

/// <summary>What a person may set about the spotter, each with its default and held to its range.</summary>
public sealed record RfDetrLimits
{
    /// <summary>Refuses a number outside its range, so no setting lets a box be drawn on less than the floor.</summary>
    /// <param name="threads">How many threads the model runs on.</param>
    /// <param name="boxScore">The score from which a find is a box.</param>
    /// <param name="faintScore">The score from which a find calls for a closer look.</param>
    /// <param name="join">When two boxes are one; its defaults when none is given.</param>
    /// <param name="still">When a faint find counts as still; its defaults when none is given.</param>
    /// <param name="things">Which things are told of; its defaults when none is given.</param>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
    public RfDetrLimits(int threads = 4, double boxScore = 0.3, double faintScore = 0.15, JoinLimits? join = null,
        StillLimits? still = null, ThingLimits? things = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(faintScore, boxScore);

        Threads = threads;
        BoxScore = RfDetrRanges.BoxScore.Hold(boxScore);
        FaintScore = RfDetrRanges.FaintScore.Hold(faintScore);
        Join = join ?? new JoinLimits();
        Still = still ?? new StillLimits();
        Things = things ?? new ThingLimits();
    }

    /// <summary>How many threads the model runs on, at least 1.</summary>
    public int Threads { get; }

    /// <summary>The score from which a find is a box, from 0.3 to 0.9.</summary>
    public double BoxScore { get; }

    /// <summary>The score from which a find calls for a closer look, from 0.05 to under the box's.</summary>
    public double FaintScore { get; }

    /// <summary>When two boxes are one.</summary>
    public JoinLimits Join { get; }

    /// <summary>When a faint find counts as still, and stops calling.</summary>
    public StillLimits Still { get; }

    /// <summary>Which things are told of beside the people and animals.</summary>
    public ThingLimits Things { get; }
}
