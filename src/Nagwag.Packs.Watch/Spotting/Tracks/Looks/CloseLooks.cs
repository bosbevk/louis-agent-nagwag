using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Tracks.Looks;

/// <summary>Remembers where a visit's looks went closely and when, to say how far back they cover the view.</summary>
/// <param name="limits">How close a look has to be, and how long it is remembered.</param>
/// <param name="clock">The steady clock the stills' times come from.</param>
internal sealed class CloseLooks(TrackLimits limits, TimeProvider clock)
{
    /// <summary>Shares of pixels don't come out exact, so a hair short still reaches.</summary>
    private const double Hair = 1e-9;

    private static readonly ViewArea WholeView = new(0, 0, 1, 1);

    private readonly Dictionary<LookedPlace, long> _lastAt = [];

    /// <summary>Takes the places of one look that it went closely over.</summary>
    public void Note(IReadOnlyList<LookedPlace> looked, long takenAt)
    {
        // Only a place as high as the view counts, so covering the view is only a matter of its width.
        foreach (var place in looked.Where(place => place.LeastWidth <= limits.CloseWidth + Hair && IsFullHigh(place)))
            _lastAt[place] = takenAt;

        foreach (var (place, at) in _lastAt)
        {
            if (clock.GetElapsedTime(at, takenAt) > limits.LongestUnseen)
                _lastAt.Remove(place);
        }
    }

    /// <summary>Forgets every look, for a new visit.</summary>
    public void Forget() => _lastAt.Clear();

    /// <summary>
    /// How far back from this look the close ones have to be counted for them to cover the view. It is none when this
    /// look didn't go over the whole view, or when all of them together don't cover it.
    /// </summary>
    public TimeSpan? CountCoveredWithin(IReadOnlyList<LookedPlace> looked, long takenAt)
    {
        // The look at the whole view finds anybody at least this wide. So two close places side by side must share this
        // much, and then anybody narrower lies wholly in one of them.
        var overview = looked.Where(place => place.WouldShow(WholeView)).Min(place => (double?)place.LeastWidth);
        if (overview is not { } mustShare)
            return null;

        foreach (var since in _lastAt.Values.Distinct().OrderDescending())
        {
            var places = _lastAt.Where(each => each.Value >= since).Select(each => each.Key.Area);
            if (Covers(places, mustShare))
                return clock.GetElapsedTime(since, takenAt);
        }

        return null;
    }

    /// <summary>Whether a place goes from the view's top to its bottom.</summary>
    private static bool IsFullHigh(LookedPlace place) =>
        place.Area.Top <= Hair && place.Area.Top + place.Area.Height >= 1 - Hair;

    /// <summary>Whether these places join up from the view's left edge to its right, each sharing this much.</summary>
    private static bool Covers(IEnumerable<ViewArea> places, double mustShare)
    {
        var reached = 0.0;
        foreach (var place in places.OrderBy(place => place.Left))
        {
            if (place.Left > Math.Max(reached - mustShare, 0) + Hair)
                break;

            reached = Math.Max(reached, place.Left + place.Width);
        }

        return reached >= 1 - Hair;
    }
}
