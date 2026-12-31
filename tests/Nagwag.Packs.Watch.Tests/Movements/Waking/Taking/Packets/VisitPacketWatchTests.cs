using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets;

/// <summary>How one sensor watch keeps taking photos while its packets are read.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class VisitPacketWatchTests
{
    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(5);

    /// <summary>The first reading can stay busy through two more checkpoints while all the stills come in.</summary>
    [Test]
    public async Task ASlowReaderLeavesCaptureOnTime_AndTheOldestWaitingPacketStays()
    {
        var clock = new VisitPacketClock();
        var began = clock.GetUtcNow();
        var captureTimes = new List<DateTimeOffset>();
        var packets = new List<VisitPacket>();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stop = new CancellationTokenSource(Bound);
        var watch = new VisitPacketWatch(clock);

        using var burst = clock.MakeBurst(stop.Token);
        var run = watch.RunAsync(4, CaptureAsync, ReadAsync, burst);
        for (var slot = 1; slot <= 18; slot++)
        {
            await clock.WaitForAlarmAsync(stop.Token);
            clock.Advance(HalfSecond);
            if (slot == 6) await started.Task.WaitAsync(stop.Token);
        }

        await clock.WaitForAlarmAsync(stop.Token);
        Assert.That(run.IsCompleted, Is.False);
        release.SetResult();
        await resumed.Task.WaitAsync(stop.Token);
        clock.Advance(HalfSecond);
        for (var slot = 20; slot <= 24; slot++)
        {
            await clock.WaitForAlarmAsync(stop.Token);
            clock.Advance(HalfSecond);
        }

        await run.WaitAsync(stop.Token);

        Assert.Multiple(() =>
        {
            Assert.That(captureTimes, Is.EqualTo(Enumerable.Range(0, 25).Select(slot => began + slot * HalfSecond)));
            Assert.That(packets.Select(packet => packet.Number), Is.EqualTo(new[] { 1, 2, 4 }));
            Assert.That(packets[0].Earlier.Select(photo => photo?.At),
                Is.EqualTo(captureTimes.Take(6).Select(at => at.AddMilliseconds(17))));
            Assert.That(packets[0].Current.At, Is.EqualTo(captureTimes[6].AddMilliseconds(17)));
            Assert.That(packets[0].Current.Photo, Is.SameAs(packets[1].Earlier[0]!.Photo));
            Assert.That(packets[0].Earlier, Does.Not.Contain(packets[0].Current));
            Assert.That(burst.Tally.DroppedPackets, Is.EqualTo(1));
            Assert.That(burst.Tally.MissedCheckpoints, Is.Zero);
        });

        /// <summary>The still's own time differs slightly from the ask.</summary>
        Task<EyePhoto?> CaptureAsync(CancellationToken token)
        {
            var at = clock.GetUtcNow();
            captureTimes.Add(at);
            return Task.FromResult<EyePhoto?>(new EyePhoto(new byte[8], "") { TakenAt = at.AddMilliseconds(17) });
        }

        /// <summary>Holds the reader until the last checkpoint.</summary>
        async Task ReadAsync(VisitPacket packet, CancellationToken token)
        {
            packets.Add(packet);
            if (packet.Number != 1)
            {
                resumed.TrySetResult();
                return;
            }

            started.TrySetResult();
            await release.Task.WaitAsync(token).ConfigureAwait(false);
        }
    }

    /// <summary>Missed slots stay empty, and a checkpoint without its own photo is counted as missed.</summary>
    [Test]
    public async Task MissedStillsLeaveGaps_AndNoEarlierStillStandsInForAFullOne()
    {
        var clock = new VisitPacketClock();
        var began = clock.GetUtcNow();
        var packets = new List<VisitPacket>();
        var captureTimes = new List<DateTimeOffset>();
        using var stop = new CancellationTokenSource(Bound);
        var watch = new VisitPacketWatch(clock);

        using var burst = clock.MakeBurst(stop.Token);
        var run = watch.RunAsync(2, CaptureAsync, ReadAsync, burst);
        await clock.WaitForAlarmAsync(stop.Token);
        clock.Advance(TimeSpan.FromSeconds(1.5));
        for (var slot = 4; slot <= 12; slot++)
        {
            await clock.WaitForAlarmAsync(stop.Token);
            clock.Advance(HalfSecond);
        }

        await run.WaitAsync(stop.Token);

        Assert.Multiple(() =>
        {
            Assert.That(captureTimes.Take(3), Is.EqualTo(new[] { began, began.AddSeconds(1.5), began.AddSeconds(2) }));
            Assert.That(packets.Count, Is.EqualTo(1));
            Assert.That(packets[0].Earlier.Select(photo => photo?.At), Is.EqualTo(new DateTimeOffset?[]
            {
                began, null, null, began.AddSeconds(1.5), null, began.AddSeconds(2.5)
            }));
            Assert.That(packets[0].Current.At, Is.EqualTo(began.AddSeconds(3)));
            Assert.That(burst.Tally.MissedCheckpoints, Is.EqualTo(1));
            Assert.That(burst.Tally.DroppedPackets, Is.Zero);
        });

        /// <summary>The camera misses one sample and one checkpoint, and gives no device time.</summary>
        Task<EyePhoto?> CaptureAsync(CancellationToken token)
        {
            var at = clock.GetUtcNow();
            captureTimes.Add(at);
            var seconds = (at - began).TotalSeconds;
            return Task.FromResult<EyePhoto?>(seconds is 2 or 6 ? null : new EyePhoto(new byte[8], ""));
        }

        /// <summary>Keeps the packets as sent.</summary>
        Task ReadAsync(VisitPacket packet, CancellationToken token)
        {
            packets.Add(packet);
            return Task.CompletedTask;
        }
    }

    /// <summary>Quiet stops the camera's next alarm and cancels a reading that is still in progress.</summary>
    [Test]
    public async Task QuietStopsBothCaptureAndTheReader()
    {
        var clock = new VisitPacketClock();
        var reading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var captures = 0;
        using var bound = new CancellationTokenSource(Bound);
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(bound.Token);
        var watch = new VisitPacketWatch(clock);

        using var burst = clock.MakeBurst(quiet.Token);
        var run = watch.RunAsync(2, CaptureAsync, ReadAsync, burst);
        for (var slot = 1; slot <= 6; slot++)
        {
            await clock.WaitForAlarmAsync(bound.Token);
            clock.Advance(HalfSecond);
        }

        await reading.Task.WaitAsync(bound.Token);
        await clock.WaitForAlarmAsync(bound.Token);
        await quiet.CancelAsync();
        Assert.That(async () => await run.WaitAsync(bound.Token), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(run.IsCanceled, Is.True);
        clock.Advance(TimeSpan.FromSeconds(3));
        Assert.That(captures, Is.EqualTo(7));

        /// <summary>Counts each camera request.</summary>
        Task<EyePhoto?> CaptureAsync(CancellationToken stop)
        {
            captures++;
            return Task.FromResult<EyePhoto?>(new EyePhoto(new byte[8], ""));
        }

        /// <summary>Holds the reader until quiet comes.</summary>
        Task ReadAsync(VisitPacket packet, CancellationToken stop)
        {
            reading.TrySetResult();
            return Task.Delay(Timeout.InfiniteTimeSpan, stop);
        }
    }
}
