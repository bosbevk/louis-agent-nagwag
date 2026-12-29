using Nagwag.Packs.Watch.Movements.Story.Room.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Open;

/// <summary>
/// One thing on the list that a photo of the visit showed. Whatever a later photo shows, it stays: a thing that isn't
/// seen is only out of sight.
/// </summary>
/// <param name="first">How it was first seen.</param>
/// <param name="at">When that was, in UTC.</param>
internal sealed class OpenThing(ThingSighting first, DateTimeOffset at)
{
    /// <summary>How many looks in a row are without it before the person hears that, since one misses easily.</summary>
    private const int MissedWhenOutOfSight = 2;

    private int _missed;
    private bool _isNewsWhenSeen;

    /// <summary>How it was last seen.</summary>
    public ThingSighting Last { get; private set; } = first;

    /// <summary>When that was.</summary>
    public DateTimeOffset LastAt { get; private set; } = at;

    /// <summary>Whether the newest look showed it.</summary>
    public bool IsInTheNewest => _missed == 0;

    /// <summary>A look shows it. Gives what the person has to hear of that; none when it was in sight before.</summary>
    public StepKind? See(ThingSighting seen, DateTimeOffset seenAt)
    {
        var isNews = _isNewsWhenSeen;
        (Last, LastAt, _missed, _isNewsWhenSeen) = (seen, seenAt, 0, false);
        return isNews ? StepKind.ThingSeenAgain : null;
    }

    /// <summary>A look didn't show it. Gives that it is out of sight, once until it is seen again.</summary>
    public StepKind? Miss()
    {
        if (++_missed != MissedWhenOutOfSight) return null;

        _isNewsWhenSeen = true;
        return StepKind.ThingOutOfSight;
    }

    /// <summary>A new visit begins with it still open, so seeing it there is news.</summary>
    public void GoOnInANewVisit() => _isNewsWhenSeen = true;
}
