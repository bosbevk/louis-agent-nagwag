using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways.Following;

/// <summary>One person or vehicle while they are followed from photo to photo.</summary>
/// <param name="first">The box they were first seen in.</param>
/// <param name="at">When that was.</param>
internal sealed class Followed(SpottedBox first, DateTimeOffset at)
{
    /// <summary>How much higher one box of somebody may be than the next, with no time between them.</summary>
    private const double MostGrowth = 1.5;

    /// <summary>How much that gets with each second.</summary>
    private const double GrowthPerSecond = 0.25;

    /// <summary>How far into the view from an edge they left by is somebody else, in shares of the box.</summary>
    private const double Inward = 0.25;

    /// <summary>A walk is taken to go on as it did for no longer than this.</summary>
    private const double LongestOnward = 1;

    private readonly List<BoxPoint> _points = [new(at, first.Area)];
    private SpottedBox _newest = first;
    private int _maybeAnimal = first.MayBeAnimal ? 1 : 0;
    private bool _isMixedUp;

    /// <summary>The newest photo that shows them.</summary>
    public BoxPoint Last => _points[^1];

    /// <summary>Whether two photos show them, so it is known how they were going.</summary>
    public bool HasGoing => _points.Count > 1;

    /// <summary>Whether they walked out of the view, and a photo after that doesn't show them.</summary>
    public bool HasLeft { get; private set; }

    /// <summary>How far across they went in a second, by the last two photos.</summary>
    private double Going => HasGoing ? (Last.Middle - _points[^2].Middle) / (Last.At - _points[^2].At).TotalSeconds : 0;

    /// <summary>Says that from here on they may be somebody else.</summary>
    public void MixUp() => _isMixedUp = true;

    /// <summary>Notes that a photo doesn't show them.</summary>
    public void Miss() => HasLeft = (Last.IsAtRight && Going > 0) || (Last.IsAtLeft && Going < 0);

    /// <summary>Notes the box they are in now.</summary>
    public void SeeAgain(SpottedBox box, DateTimeOffset now)
    {
        _points.Add(new BoxPoint(now, box.Area));
        _newest = box;
        if (box.MayBeAnimal) _maybeAnimal++;
    }

    /// <summary>Where their middle is expected to be when they go on as they did.</summary>
    public double ExpectMiddle(DateTimeOffset now) =>
        Last.Middle + Going * Math.Min((now - Last.At).TotalSeconds, LongestOnward);

    /// <summary>Whether this box may be theirs at all.</summary>
    public bool CanBe(SpottedBox box, BoxPoint point)
    {
        if (box.Kind != _newest.Kind || Last.IsTooFarFrom(point) || HasLeftBefore(point)) return false;
        if (Last.IsCut || point.IsCut) return true;

        var (one, other) = (Last.Area.Height, point.Area.Height);
        var most = MostGrowth + GrowthPerSecond * (point.At - Last.At).TotalSeconds;
        return Math.Max(one, other) <= Math.Min(one, other) * most;
    }

    /// <summary>What is known of their way.</summary>
    public SeenWay ToWay()
    {
        var canTell = !_isMixedUp && _maybeAnimal * 2 <= _points.Count;
        return new SeenWay(_newest.Kind, _newest, Last.At, _points, canTell ? WayLegs.Find(_newest.Kind, _points) : []);
    }

    /// <summary>
    /// Whether they were walking out of the view, and this box is further inside it. That is whoever came behind them.
    /// </summary>
    private bool HasLeftBefore(BoxPoint point)
    {
        var inward = Inward * Last.Area.Width;
        return (Last.IsAtRight && Going > 0 && point.Middle < Last.Middle - inward) ||
            (Last.IsAtLeft && Going < 0 && point.Middle > Last.Middle + inward);
    }
}
