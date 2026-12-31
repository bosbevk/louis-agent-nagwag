using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Follows a movement with the photos the Eye takes every half second, for as long as its sensors notice something, and
/// has a model read them three seconds at a time. The ordinary looks go on beside it, and take the newest photo.
/// </summary>
/// <remarks>
/// Producer and consumer: taking the photos in and reading them are two tasks with room for one packet between them, so
/// photos go on coming however long a model thinks, and what waits never grows.
/// </remarks>
internal sealed class StreamedPacketWatch(AwakeParts parts, StoryLook story, StreamSource source, VisitAction action,
    TimeProvider clock)
{
    /// <summary>How long the sensors have to be quiet before no more photos are asked for.</summary>
    private const int QuietLooks = 3;

    private static readonly TimeSpan LookAtTheSensorsEvery = TimeSpan.FromSeconds(1);

    private readonly EyePhotoStream _stream = new(source, StreamLimits.Default, clock);
    private readonly SinglePhotosInstead _instead = new(parts, clock);

    /// <summary>What looks at each photo as it comes; none where the host has no detector.</summary>
    private readonly StillObserver? _observer = parts.PacketInput is { } input ? new StillObserver(input, clock) : null;

    /// <summary>
    /// Follows this movement to its end. Whether the model's provider had no money left for a packet.
    /// </summary>
    /// <param name="offer">The ordinary look's still, with all this goes by.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public async Task<bool> RunAsync(PacketOffer offer, CancellationToken ending)
    {
        if (_instead.IsNow || !action.CanRead(story) || !offer.SensorsNotice()) return false;

        var at = offer.First.TakenAt ?? clock.GetUtcNow();
        using var burst = new PacketBurst(Timeout.InfiniteTimeSpan, PacketReading.LongestFor(action, story), clock,
            offer.Quiet, ending, offer.Stills);
        var reading = new PacketReading(parts, story, action, burst);
        var waiting = new WaitingPacket();
        // The detector has the newest photo. One it had no time for is counted and let go.
        var stills = Channel.CreateBounded<EyePhoto>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true },
            _ => burst.Tally.NoteNotLooked());
        try
        {
            await Task.WhenAll(TakeAsync(offer, burst, waiting, stills.Writer), EndWhenQuietAsync(offer, burst),
                ObserveAsync(stills.Reader, burst), ReadAsync(waiting, reading, burst)).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (burst.StillsEnd.IsCancellationRequested)
        {
            // It was stopped. The line below says why.
        }
        catch (Exception fault)
        {
            parts.Log.WriteFault(at, fault);
        }

        if (burst.IsWorthALine) parts.Log.WriteBurst(at, burst.Why, burst.Tally);
        return reading.RanOutOfCredit;
    }

    /// <summary>Takes the photos in until they are over, and leaves what they make for the reader.</summary>
    private async Task TakeAsync(PacketOffer offer, PacketBurst burst, WaitingPacket waiting,
        ChannelWriter<EyePhoto> stills)
    {
        var maker = new PacketMaker();
        try
        {
            var trouble = await _stream.RunAsync(MayAskAsync, Hear, burst.StillsEnd).ConfigureAwait(false);
            if (trouble is StreamTrouble.AnotherEye)
            {
                // Another Eye's chat isn't this one, so nothing more is paid for either.
                await burst.EndAllAsync(PacketEnd.AnotherEye).ConfigureAwait(false);
                return;
            }

            _instead.Begin(trouble, offer.SensorsNotice());
            await burst.EndStillsAsync(PacketEnd.NoStill).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (burst.StillsEnd.IsCancellationRequested)
        {
            // The photos are over, and what was taken in is still read unless all of it was stopped.
        }
        finally
        {
            // Before the reads go on, or a look would wait for a still that never comes.
            burst.Stills.End();
            stills.TryComplete();
            if (!burst.Stop.IsCancellationRequested && maker.Finish() is { } last) Leave(last);
            waiting.Complete();
        }

        // Says what stands against asking the Eye now.
        async Task<StreamTrouble?> MayAskAsync(CancellationToken stop)
        {
            if (!action.CanRead(story)) await burst.EndStillsAsync(PacketEnd.NotReadable).ConfigureAwait(false);
            stop.ThrowIfCancellationRequested();

            var guard = new PhotoAttempt(parts.Hold, () => offer.Quiet.IsCancellationRequested);
            if (await guard.MayAskAsync(stop).ConfigureAwait(false)) return null;

            return guard.Hold switch
            {
                PhotoHold.AnotherEye => StreamTrouble.AnotherEye,
                PhotoHold.HealthUnread or PhotoHold.OpeningUnread => StreamTrouble.EyeLost,
                _ => StreamTrouble.NotAllowed
            };
        }

        // Takes in the next photo, or that the Eye has none at a number, which never means that nobody was there.
        void Hear(StreamPart part)
        {
            if (part.Photo is not { AskedAt: { } since, TakenAt: { } takenAt } photo)
            {
                burst.Tally.NoteMissing(part.Missing, part.Why);
                return;
            }

            if (!burst.HasBegun) burst.Begin();
            burst.Tally.NoteStill();
            burst.Stills.Add(photo, clock.GetUtcNow() - clock.GetElapsedTime(since));
            if (_observer is not null) stills.TryWrite(photo);
            if (maker.Take(photo, takenAt) is { } packet) Leave(packet);
        }

        void Leave(VisitPacket packet) => burst.Tally.NoteLeftOut(waiting.Put(packet));
    }

    /// <summary>Ends the photos once the sensors have noticed nothing for a while, with a last packet.</summary>
    private async Task EndWhenQuietAsync(PacketOffer offer, PacketBurst burst)
    {
        var quiet = 0;
        while (quiet < QuietLooks)
        {
            await Task.Delay(LookAtTheSensorsEvery, clock, burst.StillsEnd)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (burst.StillsEnd.IsCancellationRequested) return;

            quiet = offer.SensorsNotice() ? 0 : quiet + 1;
        }

        await burst.EndStillsAsync(PacketEnd.LastCheck).ConfigureAwait(false);
    }

    /// <summary>Has the detector look at the photos as they come, one at a time.</summary>
    private async Task ObserveAsync(ChannelReader<EyePhoto> stills, PacketBurst burst)
    {
        if (_observer is null) return;

        await foreach (var photo in stills.ReadAllAsync(burst.StillsEnd).ConfigureAwait(false))
            await _observer.ObserveAsync(photo, burst.Tally, burst.StillsEnd).ConfigureAwait(false);
    }

    /// <summary>Has the packets read one after the other, and once the photos are over only for a while.</summary>
    private async Task ReadAsync(WaitingPacket waiting, PacketReading reading, PacketBurst burst)
    {
        using var late = new CancellationTokenSource(Timeout.InfiniteTimeSpan, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(burst.Stop, late.Token);
        await using var over = burst.StillsEnd.Register(() => late.CancelAfter(burst.ReadsWithin));
        try
        {
            while (await waiting.TakeAsync(either.Token).ConfigureAwait(false) is { } packet)
                await reading.ReadAsync(packet, either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (either.IsCancellationRequested)
        {
            // All of it was stopped, or the last packets took too long.
        }
        catch
        {
            // With nobody left to read them, no more photos are taken.
            await burst.EndStillsAsync(PacketEnd.Fault).ConfigureAwait(false);
            throw;
        }
        finally
        {
            if (waiting.TakeNow() is not null) burst.Tally.NoteDropped();
        }
    }
}
