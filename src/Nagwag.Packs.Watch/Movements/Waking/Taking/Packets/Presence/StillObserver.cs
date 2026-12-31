using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

/// <summary>
/// Asks the local detector about one still at a time, and lets go of one that blocks, hangs or breaks. While such a
/// one is still at work, in a later burst too, it gets no other.
/// </summary>
/// <param name="input">The detector, and how long what it says is worth anything.</param>
/// <param name="clock">The steady time.</param>
internal sealed class StillObserver(DesktopPacketInput input, TimeProvider clock)
{
    private Task _working = Task.CompletedTask;

    /// <summary>
    /// What the detector sees in this still, as old as the ask for it. A still it gave no answer about says nothing.
    /// </summary>
    public async Task<VisitSighting> ObserveAsync(EyePhoto photo, PacketTally tally, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        var notLooked = new VisitSighting(VisitSubject.NotLooked, photo.AskedAt ?? clock.GetTimestamp());
        // A still with no time of its own can't say who is there now.
        if (photo.AskedAt is not { } askedAt)
        {
            tally.NoteNotLooked();
            return notLooked;
        }

        if (!_working.IsCompleted)
        {
            tally.NoteDetectorFailure();
            return notLooked;
        }

        // It has a stop and a thread of its own, so whatever it does with either holds up nobody here.
        var letGo = new CancellationTokenSource();
        var asked = Task.Run(() => input.Observe(photo, letGo.Token), CancellationToken.None);
        _working = asked;
        try
        {
            var subject = await asked.WaitAsync(input.FreshFor, clock, stop).ConfigureAwait(false);
            if (subject is VisitSubject.NotLooked) tally.NoteNotLooked();
            return new VisitSighting(subject, askedAt);
        }
        catch (Exception) when (!stop.IsCancellationRequested)
        {
            // It broke, or an answer now would be too old to say who is there. Its words may be the picture's.
            tally.NoteDetectorFailure();
            return notLooked;
        }
        finally
        {
            // Never waited for, since what the detector hung on its stop may block as well.
            if (!asked.IsCompleted) _ = letGo.CancelAsync();
        }
    }
}
