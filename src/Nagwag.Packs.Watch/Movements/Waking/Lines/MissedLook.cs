using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// The movement nobody could look at because the Eye didn't answer or its photo broke off, which keeps its look until
/// one comes. The waking's one loop alone uses it.
/// </summary>
/// <param name="clock">The time.</param>
internal sealed class MissedLook(TimeProvider clock)
{
    /// <summary>
    /// How many turns it may take. Each wakes a model, where asking an Eye that is away costs nothing and has no end.
    /// </summary>
    private const int MostTurns = 3;

    /// <summary>From this long ago on, the person is told when the movement was.</summary>
    private static readonly TimeSpan LongAgo = TimeSpan.FromMinutes(1);

    private Moved? _moved;
    private int _turns;
    private bool _saidEyeIsAway;

    /// <summary>The movement; none when none was missed.</summary>
    public Moved? Moved => _moved;

    /// <summary>Whether it still gets a look by itself.</summary>
    public bool IsWaiting => _moved is not null && _turns < MostTurns;

    /// <summary>
    /// Nobody could look, and why. A movement is kept from the first time the Eye is away or its photo breaks off, and
    /// given up once it had its turns.
    /// </summary>
    public void Note(Moved moved, NoLook why)
    {
        if (_moved is not null)
        {
            if (!IsWaiting) Drop();
        }
        else if (why is NoLook.EyeAway or NoLook.NoPhoto)
            _moved = moved;
    }

    /// <summary>A turn begins, which is one for it too.</summary>
    public void NoteTurn()
    {
        if (_moved is not null) _turns++;
    }

    /// <summary>Whether the person may be told now that the Eye is away: once for each movement that waits.</summary>
    public bool MaySayEyeIsAway()
    {
        if (_saidEyeIsAway) return false;

        _saidEyeIsAway = _moved is not null;
        return true;
    }

    /// <summary>Nobody looks at it any more.</summary>
    public void Drop() => (_moved, _turns, _saidEyeIsAway) = (null, 0, false);

    /// <summary>
    /// A look came to something, which is the one it waited for. Says that it sees again, with when the movement was if
    /// that is long ago, and that nobody was there by then.
    /// </summary>
    /// <param name="lookAt">When that look began.</param>
    /// <param name="end">What it left.</param>
    /// <param name="seesAgain">Whether the person hears that it sees again anyway.</param>
    public IReadOnlyList<AwakeNews> TellLooked(DateTimeOffset lookAt, TurnEnd end, bool seesAgain)
    {
        var missed = end.Seen is null ? null : _moved;
        // A turn that looked at nothing leaves it waiting, unless it was the last one.
        if (end.Seen is not null || !IsWaiting) Drop();

        var longAgo = missed is { At: var at } && clock.GetUtcNow() - at >= LongAgo ? at : (DateTimeOffset?)null;
        List<AwakeNews> told = [];
        if (seesAgain || longAgo is not null)
            told.Add(new AwakeNews(lookAt, Said: null, NoLook.SeesAgain) { MissedAt = longAgo });
        if (missed is not null && end is { Reading: not null, MostPeople: PeopleSeen.None })
            told.Add(new AwakeNews(lookAt, Said: null, NoLook.NobodyByThen, PhotoAt: end.Seen!.TakenAt));
        return told;
    }
}
