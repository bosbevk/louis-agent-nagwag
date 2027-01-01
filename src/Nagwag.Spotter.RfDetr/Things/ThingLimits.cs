using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Spotter.RfDetr.Things;

/// <summary>Which things are told of, and how sure the model has to be of one.</summary>
public sealed record ThingLimits
{
    /// <summary>Refuses a score outside its range.</summary>
    /// <param name="score">The score from which a thing is told of.</param>
    /// <param name="kinds">The kinds that are told of, all when none is given; an empty list is no thing.</param>
    /// <exception cref="ArgumentOutOfRangeException">The score is outside its range.</exception>
    public ThingLimits(double score = 0.5, IEnumerable<ThingKind>? kinds = null)
    {
        Score = RfDetrRanges.ThingScore.Hold(score);
        Kinds = new HashSet<ThingKind>(kinds ?? Enum.GetValues<ThingKind>());
    }

    /// <summary>The score from which a thing is told of, from 0.3 to 0.9.</summary>
    public double Score { get; }

    /// <summary>The kinds that are told of.</summary>
    public IReadOnlySet<ThingKind> Kinds { get; }
}
