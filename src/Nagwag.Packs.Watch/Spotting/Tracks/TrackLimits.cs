using System.Runtime.CompilerServices;
using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>
/// How the tracker decides that two boxes of two stills are one and the same. Every number is a first guess, to be
/// measured on real stills. A doubted or new track costs a read and hides nobody, so a range goes no further than its
/// default toward keeping an old number.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record TrackLimits
{
    /// <summary>Refuses a number outside its range.</summary>
    /// <param name="reachAtOnce">The reach in body heights with no time gone by.</param>
    /// <param name="reachPerSecond">How many body heights the reach grows each second.</param>
    /// <param name="longestReach">The furthest the reach ever grows, in body heights.</param>
    /// <param name="heightChange">How many times higher or lower a box may get before it is doubted.</param>
    /// <param name="endsAfter">
    /// How long a track is held while looks that would have shown it don't; four seconds when none is given.
    /// </param>
    /// <param name="mostTracks">How many tracks are held at once.</param>
    /// <param name="clearlyMoreShared">How much more of a box another has to share to be clearly the one.</param>
    /// <param name="clearlyNearer">How many body heights nearer another has to be to be clearly the one.</param>
    /// <param name="viewShape">How many times wider than high the camera's view is.</param>
    /// <param name="longestUnseen">
    /// How long a track is held unseen, whatever was looked at; ten seconds when none is given.
    /// </param>
    /// <param name="widthChange">How many times wider or narrower a box may get before it is doubted.</param>
    /// <param name="closeWidth">
    /// How narrow somebody a place must be able to show for a look there to count as close, as a share of the view's
    /// width.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
    public TrackLimits(double reachAtOnce = 0.25, double reachPerSecond = 1, double longestReach = 2.5,
        double heightChange = 1.3, TimeSpan? endsAfter = null, int mostTracks = 16, double clearlyMoreShared = 0.2,
        double clearlyNearer = 0.25, double viewShape = 16.0 / 9, TimeSpan? longestUnseen = null,
        double widthChange = 1.5, double closeWidth = 0.02)
    {
        ReachAtOnce = Hold(ReachAtOnceRange, reachAtOnce);
        ReachPerSecond = Hold(ReachPerSecondRange, reachPerSecond);
        LongestReach = Hold(LongestReachRange, longestReach);
        HeightChange = Hold(HeightChangeRange, heightChange);
        EndsAfter = Hold(EndsAfterRange, endsAfter ?? EndsAfterRange.Most, nameof(endsAfter));
        MostTracks = Hold(MostTracksRange, mostTracks);
        ClearlyMoreShared = Hold(ClearlyMoreSharedRange, clearlyMoreShared);
        ClearlyNearer = Hold(ClearlyNearerRange, clearlyNearer);
        ViewShape = Hold(ViewShapeRange, viewShape);
        LongestUnseen = Hold(LongestUnseenRange, longestUnseen ?? LongestUnseenRange.Most, nameof(longestUnseen));
        WidthChange = Hold(WidthChangeRange, widthChange);
        CloseWidth = Hold(CloseWidthRange, closeWidth);
    }

    /// <summary>A longer reach with no time gone by would hand a number to whoever stands beside.</summary>
    private static readonly AllowedRange<double> ReachAtOnceRange = new(0, 0.25);

    /// <summary>Faster than this, a newcomer is soon within the reach of one who left.</summary>
    private static readonly AllowedRange<double> ReachPerSecondRange = new(0, 1);

    /// <summary>The bounds of the furthest reach.</summary>
    private static readonly AllowedRange<double> LongestReachRange = new(0.25, 2.5);

    /// <summary>Only doubts more often than the default.</summary>
    private static readonly AllowedRange<double> HeightChangeRange = new(1, 1.3);

    /// <summary>Only doubts more often than the default.</summary>
    private static readonly AllowedRange<double> WidthChangeRange = new(1, 1.5);

    /// <summary>Only calls a still or a view covered less often than the default.</summary>
    private static readonly AllowedRange<double> CloseWidthRange = new(0, 0.02);

    /// <summary>
    /// Under the least, somebody found only in every fifth short look, half a second apart, would be new each time.
    /// </summary>
    private static readonly AllowedRange<TimeSpan> EndsAfterRange =
        new(TimeSpan.FromSeconds(2.5), TimeSpan.FromSeconds(4));

    /// <summary>
    /// From as long as a track may be held anyway, to twice the five short looks a second apart that go round the view.
    /// </summary>
    private static readonly AllowedRange<TimeSpan> LongestUnseenRange =
        new(EndsAfterRange.Most, TimeSpan.FromSeconds(10));

    /// <summary>With fewer, more stills are said to be uncertain.</summary>
    private static readonly AllowedRange<int> MostTracksRange = new(1, 16);

    /// <summary>Only doubts more often than the default.</summary>
    private static readonly AllowedRange<double> ClearlyMoreSharedRange = new(0.2, 1);

    /// <summary>Only doubts more often than the default.</summary>
    private static readonly AllowedRange<double> ClearlyNearerRange = new(0.25, 2.5);

    /// <summary>From a square view to one three times as wide as high.</summary>
    private static readonly AllowedRange<double> ViewShapeRange = new(1, 3);

    /// <summary>
    /// The reach in body heights with no time gone by. A body height is the height of the lower of the two boxes
    /// compared, so a small box reaches less far.
    /// </summary>
    public double ReachAtOnce { get; }

    /// <summary>How many body heights the reach grows each second.</summary>
    public double ReachPerSecond { get; }

    /// <summary>The furthest the reach ever grows, in body heights.</summary>
    public double LongestReach { get; }

    /// <summary>How many times higher or lower a box may get before its track is doubted.</summary>
    public double HeightChange { get; }

    /// <summary>
    /// A track ends once a look that would have shown it doesn't, longer than this after it was last found. One found
    /// again after longer than this, or after such a look missed it, is doubted.
    /// </summary>
    public TimeSpan EndsAfter { get; }

    /// <summary>
    /// A track unseen for longer than this ends, whether or not anybody looked where it was. A close look older than
    /// this no longer counts for covering the view.
    /// </summary>
    public TimeSpan LongestUnseen { get; }

    /// <summary>How many tracks are held at once.</summary>
    public int MostTracks { get; }

    /// <summary>How much more of a box another has to share to be clearly the one.</summary>
    public double ClearlyMoreShared { get; }

    /// <summary>How many body heights nearer another has to be to be clearly the one.</summary>
    public double ClearlyNearer { get; }

    /// <summary>
    /// How many times wider than high the view is. A box is told in shares of the view, so this makes a way across and
    /// a way down the same length. The Eye's still is 2304 by 1296.
    /// </summary>
    public double ViewShape { get; }

    /// <summary>
    /// How many times wider or narrower a box may get, counted from the last time it was doubted or else first found,
    /// before its track is doubted. Arms and turning change a width more than a height.
    /// </summary>
    public double WidthChange { get; }

    /// <summary>
    /// A look went closely over a place when it would have shown somebody there this wide, as a share of the view's
    /// width. The spotter's pieces do, and its look at the whole view doesn't.
    /// </summary>
    public double CloseWidth { get; }

    /// <summary>The value itself when the range allows it.</summary>
    private static T Hold<T>(AllowedRange<T> range, T value,
        [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : IComparable<T> =>
        range.Allows(value) ? value : throw new ArgumentOutOfRangeException(name);
}
