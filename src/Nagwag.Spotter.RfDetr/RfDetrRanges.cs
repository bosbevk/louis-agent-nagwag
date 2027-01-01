using System.Runtime.CompilerServices;
using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Spotter.RfDetr;

/// <summary>
/// What each number of the spotter may be. The ones that join boxes and the ones for what stays still open to one side
/// only: a person may have it keep more boxes and call more often, and never have it lose somebody more easily than it
/// does today.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public static class RfDetrRanges
{
    /// <summary>The score that makes a box. Under the least, shadows and shelves would be people.</summary>
    public static AllowedRange<double> BoxScore { get; } = new(0.3, 0.9);

    /// <summary>The score that calls for a look, as long as it is lower than the one that makes a box.</summary>
    public static AllowedRange<double> FaintScore { get; } = new(0.05, 0.9);

    /// <summary>The score that makes a thing worth telling of.</summary>
    public static AllowedRange<double> ThingScore { get; } = new(0.3, 0.9);

    /// <summary>How near a piece's side a box is taken for cut. Any further, whole people would be too.</summary>
    public static AllowedRange<double> CutEdge { get; } = new(0, 0.01);

    /// <summary>How much of a cut box another has to cover before the cut one goes.</summary>
    public static AllowedRange<double> CutCovered { get; } = new(0.5, 1);

    /// <summary>How much two boxes from two runs have to share to be one.</summary>
    public static AllowedRange<double> SameAcrossRuns { get; } = new(0.5, 1);

    /// <summary>How much two boxes from one run have to share to be one.</summary>
    public static AllowedRange<double> SameInOneRun { get; } = new(0.8, 1);

    /// <summary>How much an animal's box has to share with a person's to be that person.</summary>
    public static AllowedRange<double> SameAsPerson { get; } = new(0.8, 1);

    /// <summary>How much of its first place a faint find has to share to count as still.</summary>
    public static AllowedRange<double> SameSpot { get; } = new(0.8, 1);

    /// <summary>How long a still spot is remembered once it isn't found any more.</summary>
    public static AllowedRange<TimeSpan> ForgottenAfter { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));

    /// <summary>How many still spots are remembered.</summary>
    public static AllowedRange<int> MostSpots { get; } = new(1, 50);

    /// <summary>The value itself when the range allows it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The range doesn't allow it.</exception>
    internal static T Hold<T>(this AllowedRange<T> range, T value,
        [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : IComparable<T> =>
        range.Allows(value) ? value : throw new ArgumentOutOfRangeException(name);
}
