using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Tells the person what money does to the looking, the day's brake and a credit that is used up, and says how long
/// the next look rests after one that came to nothing. The waking's one loop alone uses it.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="visit">The visit that goes on, which knows what was said of it already.</param>
/// <param name="isQuiet">Whether the person asked for quiet.</param>
/// <param name="tell">Tells the person one thing, with no photo.</param>
/// <param name="tellSkipped">Gives what moved no turn, and tells the person why.</param>
internal sealed class MoneyTeller(AwakeParts parts, VisitBook visit, Func<bool> isQuiet, Action<AwakeNews> tell,
    Action<DateTimeOffset, NoLook> tellSkipped)
{
    /// <summary>Whether the person was told the credit is used up, and not yet that there is credit again.</summary>
    private bool _outOfCredit;

    /// <summary>Whether the model took a request of the last turn down, or gave it no answer.</summary>
    private bool _wasRefused;

    /// <summary>Whether it has stopped with the credit used up.</summary>
    public bool IsOutOfCredit => _outOfCredit;

    /// <summary>
    /// Whether the day's brake lets a look begin. Past it the person hears that it stopped, and near it they are warned
    /// once while the look goes on.
    /// </summary>
    public bool MayAfford(DateTimeOffset movementAt, DayBrake brake)
    {
        if (brake.IsReached)
        {
            tellSkipped(movementAt, NoLook.DayFull);
            return false;
        }

        if (brake.TakeWarning() && !isQuiet())
            tell(new AwakeNews(movementAt, Said: null, NoLook.DayNearlyFull));
        return true;
    }

    /// <summary>
    /// Whether the look that is due came by itself and the day still has no room for it. It then only waits on, and
    /// nothing is asked of the Eye.
    /// </summary>
    public bool StillWaitsForRoom(DayBrake brake)
    {
        if (visit.HasMoved || !brake.IsReached) return false;

        visit.Skip();
        return true;
    }

    /// <summary>
    /// Has the next look come by itself while somebody stays. With the day's most used up it says so, once in the
    /// visit, and the look comes once there is room.
    /// </summary>
    /// <param name="now">The time now.</param>
    /// <param name="brake">The day's brake.</param>
    /// <param name="failed">Whether the last look came to nothing.</param>
    public void LookOn(DateTimeOffset now, DayBrake brake, bool failed)
    {
        if (!brake.IsReached)
        {
            visit.StillNoticed(now, RestAfter(failed));
            return;
        }

        if (!visit.SaidDayFull && !isQuiet()) tellSkipped(now, NoLook.DayFull);
        visit.WaitForRoom(now, brake.UntilRoom());
    }

    /// <summary>
    /// Has the look at a missed movement come by itself, though the sensors notice nothing: after the rest of a look
    /// that failed, more seldom while no sensor can be heard, and with the day's most used up once there is room. The
    /// Eye's first answer after a silence brings it sooner.
    /// </summary>
    public void LookForMissed(DateTimeOffset now, DayBrake brake, bool isSilent)
    {
        var isSeldom = isSilent || visit.Missed.IsSeldom;
        var rest = isSeldom ? WakeLimits.WhileSilent : RestAfter(failed: true)!.Value;
        visit.LookByItself(now, brake.IsReached ? brake.UntilRoom() : rest);
    }

    /// <summary>
    /// How long the next look waits after a turn that came to nothing or was refused, whoever its photo showed; none
    /// after any other.
    /// </summary>
    private TimeSpan? RestAfter(bool failed)
    {
        if (!failed && !_wasRefused) return null;

        if (_outOfCredit) return WakeLimits.AfterNoCredit;
        // One photo lost on the way says nothing against the next, which waits by itself for an Eye that is silent.
        return visit.Missed.IsLostOnce ? WakeLimits.BetweenFailures : WakeLimits.AfterAFailure;
    }

    /// <summary>
    /// Takes in whether a turn was refused, and says once that there is credit again. Only a turn that came to its end
    /// shows that there is.
    /// </summary>
    public void TellCreditBack(DateTimeOffset movementAt, ModelRefusal? refused)
    {
        _wasRefused = refused is not (null or ModelRefusal.NotRefused);
        if (!_outOfCredit || refused is not null) return;

        _outOfCredit = false;
        tell(new AwakeNews(movementAt, Said: null, NoLook.CreditBack));
    }

    /// <summary>Says once that the credit is used up, and has the sensors' own lines go on.</summary>
    public void TellNoCredit(DateTimeOffset movementAt)
    {
        parts.Lines.GiveUp();
        if (!_outOfCredit) tell(new AwakeNews(movementAt, Said: null, NoLook.NoCredit));
        _outOfCredit = true;
        parts.Log.Write(movementAt, NoLook.NoCredit);
    }
}
