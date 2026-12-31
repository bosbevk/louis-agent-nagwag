using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>
/// A tracker and the stills a test hands it, each told by the second it was taken at. It makes the boxes too: all are
/// as wide as 0.08 of the view and 0.4 high unless a test says otherwise, so a body height across is 0.225 of the view.
/// </summary>
internal sealed class FollowedStills
{
    /// <summary>The height of a box here, in shares of the view.</summary>
    public const double Height = 0.4;

    /// <summary>The width of a box here, in shares of the view.</summary>
    private const double Width = 0.08;

    /// <summary>How many of the model's pixels wide a box has to be to be found, of the 384 across a place.</summary>
    private const double LeastShare = 16.0 / 384;

    private readonly FakeTimeProvider _clock = new();
    private readonly LocalTracker _tracker;
    private readonly long _start;
    private long _number;

    /// <summary>A tracker with these limits, or the default ones.</summary>
    public FollowedStills(TrackLimits? limits = null)
    {
        _tracker = new LocalTracker(limits ?? new TrackLimits(), _clock);
        _start = _clock.GetTimestamp();
    }

    /// <summary>Starts a new visit at this second.</summary>
    public void Clear(double second)
    {
        _clock.Advance(_clock.GetElapsedTime(_clock.GetTimestamp(), Stamp(second)));
        _tracker.Clear();
    }

    /// <summary>The whole view as the spotter looks at it, which finds nobody narrow.</summary>
    public static LookedPlace WholeView => new(new ViewArea(0, 0, 1, 1), LeastShare);

    /// <summary>
    /// One of the spotter's five pieces, counted from the left from 0: a third of the view wide, each half a piece
    /// further on.
    /// </summary>
    public static LookedPlace Piece(int step) => new(new ViewArea(step / 6.0, 0, 1 / 3.0, 1), LeastShare / 3);

    /// <summary>Follows a still the spotter looked at quickly: the whole view and one piece.</summary>
    public TrackedStill Short(double second, int piece, params SpottedBox[] boxes) =>
        FollowLooked(second, boxes, SpotterCare.NextPiece, callsForALook: false, WholeView, Piece(piece));

    /// <summary>Follows a still the spotter looked all over: the whole view and each piece.</summary>
    public TrackedStill All(double second, params SpottedBox[] boxes) =>
        FollowLooked(
            second, boxes, SpotterCare.AllPieces, callsForALook: false,
            [WholeView, .. Enumerable.Range(0, 5).Select(Piece)]);

    /// <summary>A person's box whose left edge and top stand where given.</summary>
    public static SpottedBox Person(double left, double top = 0.3, double height = Height, double width = Width) =>
        new(SpottedKind.Person, new ViewArea(left, top, width, height), 0.8);

    /// <summary>An animal's box whose left edge and top stand where given.</summary>
    public static SpottedBox Animal(double left, double top = 0.3) =>
        new(SpottedKind.Animal, new ViewArea(left, top, Width, Height), 0.8);

    /// <summary>Follows a still that was looked at all over and showed these boxes.</summary>
    public TrackedStill At(double second, params SpottedBox[] boxes) => Follow(second, boxes);

    /// <summary>Follows a still that was looked at, with what else a test says of the look.</summary>
    public TrackedStill Follow(
        double second, SpottedBox[] boxes, SpotterCare care = SpotterCare.AllPieces, bool callsForALook = false) =>
        FollowLooked(second, boxes, care, callsForALook, new LookedPlace(new ViewArea(0, 0, 1, 1), LeastWidth: 0));

    /// <summary>
    /// Follows a still looked at quickly: all over for somebody at least 0.04 of the view wide, and in this place for
    /// anybody.
    /// </summary>
    public TrackedStill Quick(double second, ViewArea closely, params SpottedBox[] boxes) =>
        FollowLooked(
            second, boxes, SpotterCare.NextPiece, callsForALook: false,
            new LookedPlace(new ViewArea(0, 0, 1, 1), LeastWidth: 0.04), new LookedPlace(closely, LeastWidth: 0));

    /// <summary>Follows a still that showed nobody, with a look through just these places.</summary>
    public TrackedStill Looked(double second, params LookedPlace[] looked) =>
        FollowLooked(second, [], SpotterCare.NextPiece, callsForALook: false, looked);

    /// <summary>Follows a still the spotter couldn't look at.</summary>
    public TrackedStill Failed(double second, SpotterFailure why = SpotterFailure.Busy) =>
        _tracker.Follow(new NotSpotted(++_number, null, why, null), Stamp(second));

    /// <summary>Follows a still whose look went through these places.</summary>
    private TrackedStill FollowLooked(
        double second, SpottedBox[] boxes, SpotterCare care, bool callsForALook, params LookedPlace[] looked) =>
        _tracker.Follow(new Spotted(++_number, null, boxes, callsForALook, care, looked), Stamp(second));

    /// <summary>The clock's steady time that many seconds after the start.</summary>
    public long Stamp(double second) => _start + (long)(second * _clock.TimestampFrequency);
}
