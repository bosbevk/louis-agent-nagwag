using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Following;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Follows a movement with the photos the Eye takes every half second, for as long as its sensors notice something, and
/// has a model read them three seconds at a time. The ordinary looks go on beside it, and take the newest photo.
/// </summary>
/// <remarks>
/// Producer and consumer: taking the photos in and reading them are two tasks with room for one packet between them, so
/// photos go on coming however long a model thinks, those of the next movement too, and what waits never grows.
/// </remarks>
internal sealed class StreamedPacketWatch(AwakeParts parts, StoryLook story, StreamSource source, VisitAction action,
    TimeProvider clock)
{
    /// <summary>How long the sensors have to be quiet before no more photos are asked for.</summary>
    private const int QuietLooks = 3;

    private static readonly TimeSpan LookAtTheSensorsEvery = TimeSpan.FromSeconds(1);

    private readonly EyePhotoStream _stream = new(source, StreamLimits.Default, clock);
    private readonly SinglePhotosInstead _instead = new(parts, clock);
    private readonly ReadingTurns _turns = new();

    /// <summary>What looks at each photo as it comes; none where the host has no detector.</summary>
    private readonly StillObserver? _observer = parts.PacketInput is { } input ? new StillObserver(input, clock) : null;

    /// <summary>Begins to follow this movement.</summary>
    /// <param name="offer">The ordinary look's still, with all this goes by.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public BurstRun Begin(PacketOffer offer, CancellationToken ending)
    {
        if (_instead.IsNow || !action.CanRead(story) || !offer.SensorsNotice()) return BurstRun.None;

        var burst = new PacketBurst(Timeout.InfiniteTimeSpan, PacketReading.LongestFor(action, story), clock,
            offer.Quiet, ending, offer.Stills)
        { QuietChanges = offer.QuietChanges };
        // The detector has the newest photo. One it had no time for is counted and let go.
        var stills = Channel.CreateBounded<EyePhoto>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true },
            _ => burst.Tally.NoteNotLooked());
        var waiting = new WaitingPacket();
        var taking = new StreamTaking(parts, offer, burst, waiting, _observer is null ? null : stills.Writer,
            () => action.CanRead(story), clock);
        var taken = taking.RunAsync(_stream, _instead);
        var all = Task.WhenAll(taken, EndWhenQuietAsync(offer, burst), ObserveAsync(stills.Reader, burst));
        return new BurstRun(taken, FinishAsync(offer, burst, waiting, taken, all));
    }

    /// <summary>
    /// Has the packets read, and writes down what all of it came to. Whether the model's provider had no money left.
    /// </summary>
    private async Task<bool> FinishAsync(PacketOffer offer, PacketBurst burst, WaitingPacket waiting, Task taken,
        Task all)
    {
        var at = offer.First.TakenAt ?? clock.GetUtcNow();
        var reading = new PacketReading(parts, story, action, burst);
        using (burst)
        {
            try
            {
                await Task.WhenAll(all, ReadAsync(waiting, reading, burst, taken)).ConfigureAwait(false);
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
    }

    /// <summary>
    /// Ends the photos once every sensor was heard to notice nothing for a while. One that can't be heard says nothing.
    /// </summary>
    private async Task EndWhenQuietAsync(PacketOffer offer, PacketBurst burst)
    {
        var quiet = 0;
        while (quiet < QuietLooks)
        {
            await Task.Delay(LookAtTheSensorsEvery, clock, burst.StillsEnd)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (burst.StillsEnd.IsCancellationRequested) return;

            quiet = offer.SensorsSaySoNobodyMoves() ? quiet + 1 : 0;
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

    /// <summary>
    /// Has the packets read one after the other, once those of the movement before are, and only for a while after the
    /// photos are over.
    /// </summary>
    private async Task ReadAsync(WaitingPacket waiting, PacketReading reading, PacketBurst burst, Task taken)
    {
        var hasTurn = false;
        try
        {
            hasTurn = await waiting.HasOneAsync(burst.Stop).ConfigureAwait(false) &&
                      await _turns.BeginAsync(burst.Stop).ConfigureAwait(false);
            if (hasTurn) await ReadInTurnAsync(waiting, reading, burst, taken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (burst.Stop.IsCancellationRequested)
        {
            // All of it was stopped.
        }
        catch
        {
            // With nobody left to read them, no more photos are taken.
            await burst.EndStillsAsync(PacketEnd.Fault).ConfigureAwait(false);
            throw;
        }
        finally
        {
            if (hasTurn) _turns.End();
            // The last packet comes when the photos are over, and is counted too.
            await taken.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (waiting.TakeNow() is not null) burst.Tally.NoteDropped();
        }
    }

    /// <summary>Has the packets read as they come, and after the last photo no longer than the burst allows.</summary>
    private async Task ReadInTurnAsync(WaitingPacket waiting, PacketReading reading, PacketBurst burst, Task taken)
    {
        using var late = new CancellationTokenSource(Timeout.InfiniteTimeSpan, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(burst.Stop, late.Token);
        var counting = CountDownAsync();
        try
        {
            while (await waiting.TakeAsync(either.Token).ConfigureAwait(false) is { } packet)
                await reading.ReadAsync(packet, either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (late.IsCancellationRequested)
        {
            // The last packets took too long.
        }
        catch
        {
            // The photos end first, since the countdown below waits for them.
            await burst.EndStillsAsync(PacketEnd.Fault).ConfigureAwait(false);
            throw;
        }
        finally
        {
            await counting.ConfigureAwait(false);
        }

        async Task CountDownAsync()
        {
            await taken.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            late.CancelAfter(burst.ReadsWithin);
        }
    }
}
