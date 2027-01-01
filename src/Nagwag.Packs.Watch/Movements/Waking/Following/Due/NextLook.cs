using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Due;

/// <summary>Says when the next look is due once one has ended. The waking's one loop alone uses it.</summary>
/// <param name="canLook">Whether there is anything to look with.</param>
/// <param name="teller">What knows how the last look ended, and what the sensors say.</param>
/// <param name="follower">What knows whether the last look left something open.</param>
/// <param name="clock">The time.</param>
internal sealed class NextLook(bool canLook, AwakeTeller teller, VisitFollower follower, TimeProvider clock)
{
    /// <summary>Whether the sensors notice something now that it can look at.</summary>
    public bool SeesSomebodyStay => canLook && teller.Signs.Sensors is SensorsNow.Notices;

    /// <summary>
    /// While the sensors notice something, the next look begins as soon as this one has ended, or after a pause when
    /// look after look showed nothing. One more also follows by itself when somebody wasn't in the last one.
    /// </summary>
    /// <param name="looked">Whether there was a look just now.</param>
    public void SetAfter(bool looked)
    {
        var stays = SeesSomebodyStay;
        var atOnce = follower.TakeAnotherLook(looked, stays);
        // In quiet what is noted here is dropped again at once, so nothing is looked at.
        if (stays || atOnce)
            teller.Money.LookOn(clock.GetUtcNow(), !looked || teller.LastFailed, atOnce, follower.SawNothing);
        else teller.Money.RestWithoutCredit();
        follower.PauseWithTheLooks();
    }

    /// <summary>Whether the finder has somebody in a photo after the last look, which showed nobody.</summary>
    private bool MissedSomebody => SeesSomebodyStay && follower.OwesSomebodyALook;

    /// <summary>
    /// Once every sensor is quiet, has one more look come by itself when somebody was there in the last photo, so no
    /// visit ends with somebody nobody looked for again. While they notice something it has one come at once when the
    /// person finder has somebody whom the last look didn't show. It is asked only while no look is due at once.
    /// </summary>
    public void SetTheLast()
    {
        if (!canLook || teller.Money.IsOutOfCredit || !(teller.Signs.OwesALook || MissedSomebody)) return;

        teller.Money.LookOn(clock.GetUtcNow(), teller.LastFailed, atOnce: true, sawNothing: false);
    }
}
