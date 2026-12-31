using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Faint;

/// <summary>
/// Remembers where each faint find was first seen, so that what never moves, a picture on a shelf, stops calling for a
/// look. It takes away no box and skips no look. One look at a time uses it.
/// </summary>
/// <param name="limits">When a find is a still one, for how long, and how many are remembered.</param>
/// <param name="clock">The time.</param>
internal sealed class StillSpots(StillLimits limits, TimeProvider clock)
{
    private readonly List<(SpottedBox First, long Seen)> _spots = [];

    /// <summary>Whether any of these finds is new or has moved, noting each one.</summary>
    public bool SeeNew(IEnumerable<SpottedBox> finds)
    {
        var now = clock.GetTimestamp();
        _spots.RemoveAll(spot => clock.GetElapsedTime(spot.Seen, now) >= limits.ForgottenAfter);

        var isNew = false;
        foreach (var find in finds)
            isNew |= See(find, now);
        return isNew;
    }

    /// <summary>Forgets every spot, so whatever is there calls once more.</summary>
    public void Forget() => _spots.Clear();

    /// <summary>Notes one find, and says whether no kept spot stands for it.</summary>
    private bool See(SpottedBox find, long now)
    {
        // An animal's spot stands for no person: somebody may have come to where the animal was.
        var index = _spots.FindIndex(spot =>
            (find.Kind != SpottedKind.Person || spot.First.Kind == SpottedKind.Person) &&
            PieceJoiner.ShareOfBoth(spot.First.Area, find.Area) >= limits.Same);
        if (index >= 0)
        {
            _spots[index] = (_spots[index].First, now);
            return false;
        }

        // The one not found for longest gives way, so at worst something calls once too often.
        if (_spots.Count == limits.Most)
            _spots.Remove(_spots.MinBy(spot => spot.Seen));

        _spots.Add((find, now));
        return true;
    }
}
