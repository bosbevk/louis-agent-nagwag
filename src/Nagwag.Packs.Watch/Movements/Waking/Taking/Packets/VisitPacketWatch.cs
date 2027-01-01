using System.Threading.Channels;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>Takes timed stills after a sensor wakes the watch, and passes each checkpoint to a reader.</summary>
/// <remarks>
/// Producer and consumer: the camera and the reader run independently, so a slow reader never slows the stills. One
/// packet may wait while another is read, and one that arrives while that place is full is counted and dropped. After
/// capture ends, a final check may wait for that place.
/// </remarks>
/// <param name="clock">The steady time to pace the camera, and UTC for a photo whose time the Eye did not give.</param>
internal sealed class VisitPacketWatch(TimeProvider clock)
{
    private const int SamplesPerPacket = 6;
    private static readonly TimeSpan SampleEvery = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Runs the burst until its stills are over and the packets taken in are read, or their time to be read is up.
    /// </summary>
    /// <param name="checkpoints">How many three-second checkpoints the watch covers.</param>
    /// <param name="capture">Takes a still with the caller's camera permissions. None leaves a gap.</param>
    /// <param name="interpret">Reads accepted packets in order. It may take longer than a checkpoint interval.</param>
    /// <param name="burst">What ends it, and where its counts are kept.</param>
    /// <param name="continues">Whether another checkpoint follows this one, including when its still was lost.</param>
    public async Task RunAsync(int checkpoints, Func<CancellationToken, Task<EyePhoto?>> capture,
        Func<VisitPacket, CancellationToken, Task> interpret, PacketBurst burst, Func<bool>? continues = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(checkpoints);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(checkpoints, int.MaxValue / SamplesPerPacket - 1);
        burst.StillsEnd.ThrowIfCancellationRequested();

        burst.Begin();
        var started = clock.GetTimestamp();
        using var reads = CancellationTokenSource.CreateLinkedTokenSource(burst.Stop);
        var options = new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true
        };
        var packets = Channel.CreateBounded<VisitPacket>(options);
        var reading = Task.Run(() => ReadAsync(packets.Reader, interpret, reads.Token));
        var taking = CaptureAsync(started, checkpoints, capture, packets.Writer, continues, burst);

        // With nobody left to read them, no more stills are taken.
        var first = await Task.WhenAny(taking, reading).ConfigureAwait(false);
        if (first == reading && !reading.IsCompletedSuccessfully)
            await burst.EndStillsAsync(PacketEnd.Fault).ConfigureAwait(false);
        await taking.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // The stills are over, however they ended, and what was taken in still has a while to be read.
        await reading.WaitAsync(burst.ReadsWithin, clock).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await reads.CancelAsync().ConfigureAwait(false);
        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        while (packets.Reader.TryRead(out var unread)) burst.Tally.NoteDropped(unread);

        burst.Stop.ThrowIfCancellationRequested();
        // A cancellation that is left here is only the stills' end or the reads', which is how a burst may end.
        if (reading.IsFaulted) await reading.ConfigureAwait(false);
        if (taking.IsFaulted) await taking.ConfigureAwait(false);
    }

    /// <summary>
    /// Captures the current slot and leaves gaps for slots that passed while the camera was busy. The first still
    /// after a checkpoint passed settles it, however late that still is.
    /// </summary>
    private async Task CaptureAsync(long started, int checkpoints, Func<CancellationToken, Task<EyePhoto?>> capture,
        ChannelWriter<VisitPacket> packets, Func<bool>? continues, PacketBurst burst)
    {
        var stop = burst.StillsEnd;
        var earlier = new VisitPhoto?[SamplesPerPacket];
        var settled = 0;
        VisitPacket? last = null;
        try
        {
            for (var slot = 0; settled < checkpoints && last is null; slot++)
            {
                var wait = slot * SampleEvery - clock.GetElapsedTime(started);
                if (wait > TimeSpan.Zero) await Task.Delay(wait, clock, stop).ConfigureAwait(false);
                stop.ThrowIfCancellationRequested();

                slot = Math.Max(slot, SlotNow(started));
                var askedAt = clock.GetUtcNow();
                var photo = await capture(stop).ConfigureAwait(false);
                stop.ThrowIfCancellationRequested();
                if (photo is not null)
                {
                    burst.Tally.NoteStill();
                    burst.Stills.Add(photo, askedAt);
                }

                var still = photo is null ? null : new VisitPhoto(slot + 1, photo.TakenAt ?? clock.GetUtcNow(), photo);

                var number = Math.Min(slot / SamplesPerPacket, checkpoints);
                if (number == settled)
                {
                    earlier[slot % SamplesPerPacket] = still;
                    continue;
                }

                // The stills kept so far belong to the oldest checkpoint, so a later one has none of them.
                var passed = number - settled - 1;
                if (passed > 0) earlier = new VisitPhoto?[SamplesPerPacket];
                burst.Tally.NoteMissed(still is null ? passed + 1 : passed);
                settled = number;

                var final = continues?.Invoke() == false;
                var packet = still is null ? null : new VisitPacket(number, Array.AsReadOnly(earlier), still)
                {
                    IsFinalCheck = final
                };
                if (final) burst.NoteEnd(PacketEnd.LastCheck);
                if (final && packet is null) return;

                last = final ? packet : null;
                if (!final && packet is not null && !packets.TryWrite(packet)) burst.Tally.NoteDropped(packet);

                // This still also starts the next interval, but it is separate from the six in its own packet.
                earlier = new VisitPhoto?[SamplesPerPacket];
                earlier[slot % SamplesPerPacket] = still;
            }

            burst.NoteEnd(PacketEnd.AllTaken);
            // Before the wait below, or a look would wait for a still that never comes.
            burst.Stills.End();
            if (last is not null) await HandInAsync(last, packets, burst).ConfigureAwait(false);
        }
        catch (Exception) when (last is null)
        {
            // What passed while the last still was awaited in vain has none either.
            var passed = Math.Min(SlotNow(started) / SamplesPerPacket, checkpoints);
            burst.Tally.NoteMissed(Math.Max(0, passed - settled));
            throw;
        }
        finally
        {
            burst.Stills.End();
            packets.TryComplete();
        }
    }

    /// <summary>
    /// Waits for room for the final check. Capture is finished, so a busy reader delays no still by it.
    /// </summary>
    private static async Task HandInAsync(VisitPacket last, ChannelWriter<VisitPacket> packets, PacketBurst burst)
    {
        try
        {
            await packets.WriteAsync(last, burst.StillsEnd).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            burst.Tally.NoteDropped(last);
            throw;
        }
    }

    /// <summary>Which half second of the burst it is now.</summary>
    private int SlotNow(long started) => (int)(clock.GetElapsedTime(started).Ticks / SampleEvery.Ticks);

    /// <summary>Reads one packet at a time so a slow reader cannot start a backlog of model calls.</summary>
    private static async Task ReadAsync(ChannelReader<VisitPacket> packets,
        Func<VisitPacket, CancellationToken, Task> interpret, CancellationToken stop)
    {
        await foreach (var packet in packets.ReadAllAsync(stop).ConfigureAwait(false))
            await interpret(packet, stop).ConfigureAwait(false);
    }
}
