using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>Runs one opted-in desktop packet event after the ordinary sensor look.</summary>
/// <remarks>
/// The guarded photographer still owns all camera asks. The host books what a packet costs with the watch's own turns.
/// </remarks>
internal sealed class DesktopPacketWatch(AwakeParts parts, StoryLook story, DesktopPacketInput input,
    VisitAction action, WakeLimits limits, TimeProvider clock)
{
    /// <summary>Kept from burst to burst, so a detector that hangs in one gets no more work in the next.</summary>
    private readonly StillObserver _observer = new(input, clock);

    /// <summary>
    /// Uses the ordinary still for confirmation and keeps the event within the watch's limits. Whether the model's
    /// provider had no money left for a packet.
    /// </summary>
    /// <param name="offer">The ordinary look's still, with all the burst goes by.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public async Task<bool> RunAsync(PacketOffer offer, CancellationToken ending)
    {
        var (first, _, _, eventAt, sensorsQuiet, _, quiet, quietChanges) = offer;
        if (!action.CanRead(story) || sensorsQuiet()) return false;

        var at = first.TakenAt ?? clock.GetUtcNow();
        using var burst = new PacketBurst(limits.TurnTime, PacketReading.LongestFor(action, story), clock, quiet,
            ending, offer.Stills)
        {
            QuietChanges = quietChanges,
            Tally = new PacketTally { WhenUnread = parts.Passed.Unread.Add }
        };
        var reading = new PacketReading(parts, story, action, burst) { Visit = offer.Visit };
        var watch = new SensorPacketWatch(clock, input.FreshFor);
        var guard = new PhotoAttempt(parts.Hold, () => quiet.IsCancellationRequested, pretendOnly: true);

        try
        {
            await watch.RunAfterTriggerAsync(input.Checkpoints, token => ObserveAsync(first, token), CaptureAsync,
                ObserveAsync, reading.ReadAsync, sensorsQuiet, burst, eventAt).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (burst.StillsEnd.IsCancellationRequested)
        {
            // It was stopped, or its time ran out before it began. The line below says which.
        }
        catch (Exception fault)
        {
            burst.NoteEnd(PacketEnd.Fault);
            parts.Log.WriteFault(at, fault);
        }

        if (burst.IsWorthALine) parts.Log.Bursts.WriteBurst(at, burst.Why, burst.Tally);
        return reading.RanOutOfCredit;

        /// <summary>What the detector says of one still.</summary>
        Task<VisitSighting> ObserveAsync(EyePhoto photo, CancellationToken token) =>
            _observer.ObserveAsync(photo, burst.Tally, token);

        /// <summary>Takes a still under the ordinary camera turn, or ends the stills when that path refuses.</summary>
        async Task<EyePhoto?> CaptureAsync(CancellationToken token)
        {
            if (!action.CanRead(story)) await burst.EndStillsAsync(PacketEnd.NotReadable).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();

            if (await TryTakeAsync(token).ConfigureAwait(false) is { } photo) return photo;

            // Another Eye's chat isn't this one, so nothing more is paid for either.
            if (guard.Hold is PhotoHold.AnotherEye) await burst.EndAllAsync(PacketEnd.AnotherEye).ConfigureAwait(false);
            else await burst.EndStillsAsync(PacketEnd.NoStill).ConfigureAwait(false);
            return null;
        }

        /// <summary>The still, or none when the Eye may not be asked, refuses or fails.</summary>
        async Task<EyePhoto?> TryTakeAsync(CancellationToken token)
        {
            try
            {
                return await story.TakePacketStillAsync(guard, token).WaitAsync(token).ConfigureAwait(false);
            }
            catch (PhotoFailedException)
            {
                // The ordinary look was already told. The camera's own refusal stands for the whole burst.
                return null;
            }
        }
    }
}
