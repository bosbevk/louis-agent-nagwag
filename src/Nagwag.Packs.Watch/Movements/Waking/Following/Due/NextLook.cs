using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Due;

/// <summary>Says when the next look is due once one has ended. The waking's one loop alone uses it.</summary>
/// <param name="parts">What the waking works with, and so whether there is anything to look with.</param>
/// <param name="teller">What knows how the last look ended, and what the sensors say.</param>
/// <param name="follower">What knows whether the last look left something open.</param>
/// <param name="visit">The visit that goes on, which has the looks that are due.</param>
/// <param name="limits">Whether the model may fall behind, and then a look waits for its sets of photos.</param>
/// <param name="readsASet">Whether the model is busy with a set of photos, or one waits for it.</param>
/// <param name="clock">The time.</param>
internal sealed class NextLook(AwakeParts parts, AwakeTeller teller, VisitFollower follower, VisitBook visit,
    WakeLimits limits, Func<bool> readsASet, TimeProvider clock)
{
    /// <summary>
    /// The longest a look waits for sets of photos. It leaves the look time to end before the line of what moved has
    /// been held for as long as it may be.
    /// </summary>
    private static readonly TimeSpan LongestWait = WakeLimits.MostHeld / 2;

    /// <summary>Since when a look that is due waits for the sets; none while none does.</summary>
    private long? _waitsSince;

    /// <summary>Whether the finder has somebody, or a car, that the last look didn't show.</summary>
    private bool _missed;

    /// <summary>Whether the sensors notice something now that it can look at.</summary>
    public bool SeesSomebodyStay => parts.CanLook && teller.Signs.Sensors is SensorsNow.Notices;

    /// <summary>
    /// How long until the next look is due; none while nothing is. One whose photo goes to the model in a set anyway
    /// waits while sets are read, unless somebody new is there.
    /// </summary>
    public TimeSpan? UntilDue()
    {
        var due = visit.UntilDue();
        if (due != TimeSpan.Zero || !MayWait())
        {
            _waitsSince = null;
            return due;
        }

        var left = LongestWait - clock.GetElapsedTime(_waitsSince ??= clock.GetTimestamp());
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>
    /// While the sensors notice something, the next look begins as soon as this one has ended, or after a pause when
    /// look after look showed nothing. One more also follows by itself when somebody wasn't in the last one.
    /// </summary>
    /// <param name="looked">Whether there was a look just now.</param>
    public void SetAfter(bool looked)
    {
        (_waitsSince, _missed) = (null, false);
        var stays = SeesSomebodyStay;
        var atOnce = follower.TakeAnotherLook(looked, stays);
        // In quiet what is noted here is dropped again at once, so nothing is looked at.
        if (stays || atOnce)
            teller.Money.LookOn(clock.GetUtcNow(), !looked || teller.LastFailed, atOnce, follower.SawNothing);
        else teller.Money.RestWithoutCredit();
        follower.PauseWithTheLooks();
    }

    /// <summary>
    /// Once every sensor is quiet, has one more look come by itself when somebody was there in the last photo, so no
    /// visit ends with somebody nobody looked for again. While they notice something it has one come at once when the
    /// person finder has somebody, or a car, that the last look didn't show. It is asked while none is due.
    /// </summary>
    public void SetTheLast()
    {
        if (!parts.CanLook || teller.Money.IsOutOfCredit || !(teller.Signs.OwesALook || MissesSomebody())) return;

        teller.Money.LookOn(clock.GetUtcNow(), teller.LastFailed, atOnce: true, sawNothing: false);
    }

    /// <summary>
    /// Whether the finder has somebody in a photo after the last look, which showed nobody, or a car that came. The
    /// finder says a car once, so it is kept until the look for it has ended.
    /// </summary>
    private bool MissesSomebody() => _missed |= SeesSomebodyStay &&
        (follower.OwesSomebodyALook || parts.Story?.Judge?.OwesACarALook() is true);

    /// <summary>
    /// Whether the look that is due shows nothing a set won't: photos still come, and the last look went well and had
    /// everybody the finder has since. A visit's first look never waits.
    /// </summary>
    private bool MayWait() => limits.ReadsEveryPacket && readsASet() && !visit.IsNew && SeesSomebodyStay &&
        !teller.LastFailed && parts.Story is { Pace.Burst: not null } && !MissesSomebody() &&
        follower.LeavesItToTheSets;
}
