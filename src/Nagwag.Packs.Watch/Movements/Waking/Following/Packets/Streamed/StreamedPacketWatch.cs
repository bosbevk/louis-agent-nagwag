using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Following;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Follows a movement with the photos the Eye takes every half second, for as long as its sensors notice something, and
/// has a model read them three seconds at a time. The ordinary looks go on beside it, and take the newest photo.
/// </summary>
/// <remarks>
/// Producer and consumer: taking the photos in and reading them are two tasks with room for a minute of packets between
/// them, so photos go on coming however long a model thinks, those of the next movement too. The newest is read first
/// and the rest after it while the photos still come, so the watch is never behind.
/// </remarks>
internal sealed class StreamedPacketWatch(AwakeParts parts, StoryLook story, StreamSource source, VisitAction action,
    WakeLimits limits, TimeProvider clock)
{
    /// <summary>How long the sensors have to be quiet before no more photos are asked for.</summary>
    private const int QuietLooks = 3;

    private static readonly TimeSpan LookAtTheSensorsEvery = TimeSpan.FromSeconds(1);

    /// <summary>How long after a movement's photos what waited may still be read, beside its last packets.</summary>
    private static readonly TimeSpan CatchUpWithin = TimeSpan.FromMinutes(2);

    private readonly EyePhotoStream _stream = new(source, StreamLimits.Default, clock);
    private readonly SinglePhotosInstead _instead = new(parts, clock);
    private readonly ReadingTurns _turns = parts.PacketTurns ?? new ReadingTurns(limits.PacketsAtOnce);
    private int _movements;

    /// <summary>What looks at each photo as it comes; none where the host has no detector.</summary>
    private readonly StillObserver? _observer = parts.PacketInput is { } input ? new StillObserver(input, clock) : null;

    /// <summary>
    /// A sensor notices something, and the look that begins a burst may still wait for a turn. Has a camera that is
    /// open from the last burst go on meanwhile, before it closes and has to rest. It never waits.
    /// </summary>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="quiet">The person asks for quiet.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public void GoOn(int quietChanges, CancellationToken quiet, CancellationToken ending)
    {
        if (!action.CanRead(story)) return;

        var guard = new PhotoAttempt(parts.Hold, () => parts.Passed.Quiet.Changes != quietChanges);
        _ = _stream.GoOnAsync(guard.MayAskAsync, quietChanges, quiet, ending);
    }

    /// <summary>Begins to follow this movement.</summary>
    /// <param name="offer">The ordinary look's still, with all this goes by.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public BurstRun Begin(PacketOffer offer, CancellationToken ending)
    {
        if (_instead.IsNow || !action.CanRead(story) || !offer.SensorsNotice()) return BurstRun.None;

        var readsWithin = PacketReading.LongestFor(action, story) + CatchUpWithin;
        var burst = new PacketBurst(Timeout.InfiniteTimeSpan, readsWithin, clock, offer.Quiet, ending, offer.Stills)
        {
            QuietChanges = offer.QuietChanges,
            Tally = new PacketTally { WhenUnread = parts.Passed.Unread.Add }
        };
        // The detector has the newest photo. One it had no time for is counted and let go.
        var stills = Channel.CreateBounded<EyePhoto>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true },
            _ => burst.Tally.NoteNotLooked());
        var waiting = new WaitingPackets();
        var taking = new StreamTaking(parts, offer, burst, waiting, _observer is null ? null : stills.Writer,
            () => action.CanRead(story), clock)
        {
            Find = still => story.Judge?.NoteStill(still, burst.Stop)
        };
        var taken = taking.RunAsync(_stream, _instead);
        var all = Task.WhenAll(taken, EndWhenQuietAsync(offer, burst), ObserveAsync(stills.Reader, burst));
        return new BurstRun(taken, FinishAsync(offer, burst, waiting, taken, all));
    }

    /// <summary>
    /// Has the packets read, and writes down what all of it came to. Whether the model's provider had no money left.
    /// </summary>
    private async Task<bool> FinishAsync(PacketOffer offer, PacketBurst burst, WaitingPackets waiting, Task taken,
        Task all)
    {
        var at = offer.First.TakenAt ?? clock.GetUtcNow();
        var reading = new PacketReading(parts, story, action, burst) { Visit = offer.Visit };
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

            if (burst.IsWorthALine) parts.Log.Bursts.WriteBurst(at, burst.Why, burst.Tally);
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
    /// Has the packets read as they come, those that had to wait too, and after the last photo only the newest unless
    /// the limits want them all, no longer than the burst allows. What isn't read is counted.
    /// </summary>
    private async Task ReadAsync(WaitingPackets waiting, PacketReading reading, PacketBurst burst, Task taken)
    {
        var movement = Interlocked.Increment(ref _movements);
        using var late = new CancellationTokenSource(Timeout.InfiniteTimeSpan, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(burst.Stop, late.Token);
        var counting = CountDownAsync();
        try
        {
            await Task.WhenAll(Enumerable.Range(0, limits.PacketsAtOnce)
                .Select(_ => ReadInTurnAsync(movement, waiting, reading, burst, either.Token))).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (either.IsCancellationRequested)
        {
            // All of it was stopped, or the last packets took too long.
        }
        finally
        {
            // The last packet comes when the photos are over, and is counted too.
            await counting.ConfigureAwait(false);
            while (waiting.TakeNow() is { } unread) burst.Tally.NoteDropped(unread);
        }

        async Task CountDownAsync()
        {
            await taken.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            // What an older one shows is no news any more, and its photos are kept. It is read only where that is free.
            var letGo = limits.ReadsEveryPacket ? [] : waiting.KeepTheNewest();
            foreach (var old in letGo) burst.Tally.NoteDropped(old);
            late.CancelAfter(burst.ReadsWithin);
        }
    }

    /// <summary>
    /// Has one packet after the other read, the newest of those that wait each time. As many of these run side by side
    /// as the model may read at once.
    /// </summary>
    private async Task ReadInTurnAsync(int movement, WaitingPackets waiting, PacketReading reading, PacketBurst burst,
        CancellationToken stop)
    {
        Task? turn = null;
        // A place in the line is always waited for, also when somebody else took the packet, or the turn would be lost.
        while (turn is not null || await waiting.HasOneAsync(stop).ConfigureAwait(false))
        {
            await (turn ?? _turns.BeginAsync(movement, stop)).ConfigureAwait(false);
            try
            {
                // Taken only now, so one that came during the wait goes first.
                if (waiting.TakeNow() is { } packet) await reading.ReadAsync(packet, stop).ConfigureAwait(false);
            }
            catch (Exception failure)
            {
                _turns.End();
                // Something broke, so no more photos are taken. A stop has its own reason already.
                if (failure is not OperationCanceledException || !stop.IsCancellationRequested)
                    await burst.EndStillsAsync(PacketEnd.Fault).ConfigureAwait(false);
                throw;
            }

            // In line again before the turn is given back, or an older movement would come in between.
            turn = waiting.HasOne ? _turns.BeginAsync(movement, stop) : null;
            _turns.End();
        }
    }
}
