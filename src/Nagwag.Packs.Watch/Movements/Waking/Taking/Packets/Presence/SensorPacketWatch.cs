using System.Threading.Channels;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

/// <summary>Runs the ordinary sensor look and, when it confirms somebody in view, the burst for that event.</summary>
/// <param name="clock">The desktop watch's time.</param>
/// <param name="freshFor">How long a local observation may grant permission to start or continue a burst.</param>
internal sealed class SensorPacketWatch(TimeProvider clock, TimeSpan freshFor)
{
    /// <summary>Runs one sensor event from its first look until the burst finishes, or the visit is stopped.</summary>
    /// <param name="checkpoints">The maximum number of checkpoints for this burst.</param>
    /// <param name="firstLook">Runs the ordinary look and supplies the local observation from its still.</param>
    /// <param name="capture">Takes one permitted burst still.</param>
    /// <param name="observe">
    /// Supplies the local observation of a still, one at a time and beside the camera. It keeps to its stop.
    /// </param>
    /// <param name="interpret">Reads one packet within this same event.</param>
    /// <param name="sensorsQuiet">A one-shot signal that the sensors have died down during this event.</param>
    /// <param name="burst">What ends the event, and where its counts are kept.</param>
    /// <param name="eventAt">When the sensor event began, if its ordinary look already ran.</param>
    public async Task RunAfterTriggerAsync(int checkpoints, Func<CancellationToken, Task<VisitSighting>> firstLook,
        Func<CancellationToken, Task<EyePhoto?>> capture,
        Func<EyePhoto, CancellationToken, Task<VisitSighting>> observe,
        Func<VisitPacket, CancellationToken, Task> interpret, Func<bool> sensorsQuiet, PacketBurst burst,
        long? eventAt = null)
    {
        burst.StillsEnd.ThrowIfCancellationRequested();
        var triggeredAt = eventAt ?? clock.GetTimestamp();
        var seen = await firstLook(burst.StillsEnd).ConfigureAwait(false);
        burst.StillsEnd.ThrowIfCancellationRequested();
        if (sensorsQuiet() || !Confirms(seen, triggeredAt)) return;

        // Room for one still, where a newer one takes the place of one nobody looked at yet.
        var options = new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = true
        };
        var stills = Channel.CreateBounded<EyePhoto>(options, _ => burst.Tally.NoteNotLooked());
        using var over = CancellationTokenSource.CreateLinkedTokenSource(burst.StillsEnd);
        var observing = Task.Run(() => ObserveAsync(over.Token));
        var check = new LastCheck();
        try
        {
            await new VisitPacketWatch(clock).RunAsync(checkpoints, CaptureAsync, interpret, burst, check.Continues)
                .ConfigureAwait(false);
        }
        finally
        {
            await over.CancelAsync().ConfigureAwait(false);
            await observing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        /// <summary>Hands each still to the observer and goes by what is known now, never waiting for more.</summary>
        async Task<EyePhoto?> CaptureAsync(CancellationToken token)
        {
            var photo = await capture(token).ConfigureAwait(false);
            if (photo is not null) stills.Writer.TryWrite(photo);
            check.Note(photo is not null && Confirms(Volatile.Read(ref seen), triggeredAt), sensorsQuiet());
            return photo;
        }

        /// <summary>
        /// Looks at the newest still, one after the other. One that wasn't looked at leaves the last sighting to
        /// stand for as long as it is fresh.
        /// </summary>
        async Task ObserveAsync(CancellationToken token)
        {
            await foreach (var still in stills.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                var sighting = await observe(still, token).ConfigureAwait(false);
                if (sighting.Subject is not VisitSubject.NotLooked) Volatile.Write(ref seen, sighting);
            }
        }
    }

    /// <summary>Only a current person sighting from this event permits a burst.</summary>
    private bool Confirms(VisitSighting sighting, long since)
    {
        var now = clock.GetTimestamp();
        return sighting.Subject == VisitSubject.Person && sighting.At >= since && sighting.At <= now &&
            clock.GetElapsedTime(sighting.At, now) < freshFor;
    }

    /// <summary>Holds one last checkpoint while the person is out of view, or after the sensors die down.</summary>
    private sealed class LastCheck
    {
        private bool _checking;
        private bool _openedThisStill;
        private bool _sensorsEnded;

        /// <summary>A fresh person sighting resumes the cadence while the sensors are still active.</summary>
        public void Note(bool confirmed, bool sensorsQuiet)
        {
            _sensorsEnded |= sensorsQuiet;
            var checking = _sensorsEnded || !confirmed;
            _openedThisStill = checking && !_checking;
            _checking = checking;
        }

        /// <summary>A loss first noticed on a checkpoint leaves one more checkpoint to make the comparison.</summary>
        public bool Continues() => !_checking || _openedThisStill;
    }
}
