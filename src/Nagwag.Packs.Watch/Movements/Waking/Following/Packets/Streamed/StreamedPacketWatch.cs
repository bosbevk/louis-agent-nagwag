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

    private readonly EyePhotoStream _stream = new(source, StreamLimits.Default, parts.Log.Bursts.WriteRead, clock);
    private readonly SinglePhotosInstead _instead = new(parts, clock);
    private readonly ReadingTurns _turns = parts.PacketTurns ?? new ReadingTurns(limits.PacketsAtOnce);
    private int _movements;
    private int _reading;

    /// <summary>The packets of the newest movement that wait; none before the first.</summary>
    private volatile WaitingPackets? _waiting;

    /// <summary>Whether a model reads a packet now, or one waits for it.</summary>
    public bool IsReading => Volatile.Read(ref _reading) > 0 || _waiting is { HasOne: true };

    /// <summary>
    /// What looks at the newest photo where the host has a detector of its own and no person finder, which would have
    /// every photo by itself.
    /// </summary>
    private readonly StillObserver? _observer = parts.PacketInput is { } input && story.Judge is null
        ? new StillObserver(input, clock)
        : null;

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

    /// <summary>
    /// A movement's single photo is asked for. Has the Eye open its camera right after it for the burst that photo is
    /// likely to begin. It never waits, and a burst begins in the same way when this fails.
    /// </summary>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="quiet">The person asks for quiet.</param>
    /// <param name="ending">The chat or its listening ends.</param>
    public void AskAhead(int quietChanges, CancellationToken quiet, CancellationToken ending)
    {
        if (!_instead.IsNow && action.CanRead(story)) _ = _stream.AskAheadAsync(quietChanges, quiet, ending);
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
        var waiting = _waiting = new WaitingPackets(FindStrip());
        var taking = new StreamTaking(parts, offer, burst, waiting, _observer is null ? null : stills.Writer,
            () => action.CanRead(story), clock);
        var taken = taking.RunAsync(_stream, _instead);
        var all = Task.WhenAll(taken, EndWhenQuietAsync(offer, burst), ObserveAsync(stills.Reader, burst));
        var counted = CountAsync(burst, taken);
        var ended = FinishAsync(offer, burst, waiting, taken, all);
        var written = WriteAsync(offer, burst, ended, counted, ending);
        return new BurstRun(taken, WasRefusedAsync(ended)) { Written = written };
    }

    /// <summary>
    /// What packets that wait have to fit in to become one. None where the model is fast, and where no person finder
    /// says on which photos somebody is.
    /// </summary>
    private StripRoom? FindStrip() => limits.ReadsEveryPacket && story.Judge is { } judge
        ? new StripRoom(limits.PacketPhotos ?? WakeLimits.PacketPhotosRange.Most,
            photo => judge.FindDone(photo.Photo) is not { HasLooked: true, Boxes.Count: 0 })
        : null;

    /// <summary>
    /// Takes the person finder's count once the photos are over. That of a burst that never began goes to the next one.
    /// </summary>
    private async Task CountAsync(PacketBurst burst, Task taken)
    {
        await taken.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (burst.HasBegun) burst.Tally.Finder = story.Judge?.Photos.EndMovement();
    }

    /// <summary>Whether the model's provider had no money left for a packet.</summary>
    private static async Task<bool> WasRefusedAsync(Task<BurstOutcome> ended) =>
        (await ended.ConfigureAwait(false)).RanOutOfCredit;

    /// <summary>
    /// Writes down what all of it came to, once the person finder looked at each photo. At the end of the chat it is
    /// written at once, and the photos that still wait count as not looked at.
    /// </summary>
    private async Task WriteAsync(PacketOffer offer, PacketBurst burst, Task<BurstOutcome> ended, Task counted,
        CancellationToken ending)
    {
        var (_, why) = await ended.ConfigureAwait(false);
        await counted.ConfigureAwait(false);
        if (burst.Tally.Finder is { } finder)
            await finder.Done.WaitAsync(ending).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (why is not null || burst.Tally.DetectorFailures > 0)
            parts.Log.Bursts.WriteBurst(offer.First.TakenAt ?? clock.GetUtcNow(), why ?? burst.Why, burst.Tally);
    }

    /// <summary>
    /// Has the packets read, and says how all of it ended.
    /// </summary>
    private async Task<BurstOutcome> FinishAsync(PacketOffer offer, PacketBurst burst, WaitingPackets waiting,
        Task taken, Task all)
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

            return new BurstOutcome(reading.RanOutOfCredit, burst.IsWorthALine ? burst.Why : null);
        }
    }

    /// <summary>How a burst ended.</summary>
    /// <param name="RanOutOfCredit">Whether the model's provider had no money left.</param>
    /// <param name="Why">Why it ended; none where it never began.</param>
    private sealed record BurstOutcome(bool RanOutOfCredit, PacketEnd? Why);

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
            Interlocked.Increment(ref _reading);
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
            finally
            {
                Interlocked.Decrement(ref _reading);
                // A look may have waited for this.
                action.News.Ring();
            }

            // In line again before the turn is given back, or an older movement would come in between.
            turn = waiting.HasOne ? _turns.BeginAsync(movement, stop) : null;
            _turns.End();
        }
    }
}
