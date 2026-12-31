using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets.Presence;

/// <summary>The desktop sensor event's ordinary look, person burst and last look out of view.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SensorPacketWatchTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);

    /// <summary>Longer than any test here plays, so only what the detector says ends a burst.</summary>
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(1);

    private readonly VisitPacketClock _clock = new();

    /// <summary>The first look always runs, and only an in-event fresh person reading starts the burst.</summary>
    [TestCase((int)VisitSubject.AnimalOnly, false, false)]
    [TestCase((int)VisitSubject.Absent, false, false)]
    [TestCase((int)VisitSubject.Uncertain, false, false)]
    [TestCase((int)VisitSubject.NotLooked, false, false)]
    [TestCase((int)VisitSubject.Person, true, false)]
    [TestCase((int)VisitSubject.Person, false, true)]
    public async Task AFirstLookWithoutBurstPermission_TakesNoBurstStills(int subject, bool stale, bool sensorsDie)
    {
        using var burst = _clock.MakeBurst(CancellationToken.None);
        var (looks, captures, isOver) = (0, 0, false);
        var watch = new SensorPacketWatch(_clock, TimeSpan.FromSeconds(1));

        await watch.RunAfterTriggerAsync(3, FirstLookAsync, CaptureAsync,
            (still, _) => Task.FromResult(new VisitSighting(VisitSubject.Person, still.AskedAt!.Value)),
            (_, _) => Task.CompletedTask, () => isOver, burst).WaitAsync(Bound);

        Assert.That((looks, captures, burst.HasBegun), Is.EqualTo((1, 0, false)));

        /// <summary>Returns the first look after the simulated detector has had time to answer.</summary>
        Task<VisitSighting> FirstLookAsync(CancellationToken stop)
        {
            looks++;
            var at = _clock.GetTimestamp();
            if (stale) _clock.Advance(TimeSpan.FromSeconds(2));
            isOver = sensorsDie;
            return Task.FromResult(new VisitSighting((VisitSubject)subject, at));
        }

        /// <summary>Counts any camera requests after the ordinary look.</summary>
        Task<EyePhoto?> CaptureAsync(CancellationToken stop)
        {
            captures++;
            return Task.FromResult<EyePhoto?>(TakeStill());
        }
    }

    /// <summary>The final check can see the person again, unless the sensors have died down.</summary>
    [TestCase(false, true, false, 2)]
    [TestCase(true, true, false, 3)]
    [TestCase(true, true, true, 2)]
    [TestCase(true, false, true, 2)]
    public async Task TheLastCheckUsesTheSameEvent(bool reacquired, bool losesSight, bool sensorsDie,
        int packetsExpected)
    {
        var began = _clock.GetUtcNow();
        var captures = new List<DateTimeOffset>();
        var packets = new List<VisitPacket>();
        var observed = Channel.CreateUnbounded<bool>();
        var read = Channel.CreateUnbounded<int>();
        var isOver = false;
        using var bound = new CancellationTokenSource(Bound);
        using var burst = _clock.MakeBurst(bound.Token);

        var run = new SensorPacketWatch(_clock, FreshFor).RunAfterTriggerAsync(4,
            _ => Task.FromResult(new VisitSighting(VisitSubject.Person, _clock.GetTimestamp())), CaptureAsync,
            ObserveAsync, ReadAsync, () => Volatile.Read(ref isOver), burst);
        for (var slot = 1; slot <= packetsExpected * 6; slot++)
        {
            // The detector was asked about the still before too, so time never moves past a sighting.
            await _clock.WaitForAlarmAsync(bound.Token);
            await observed.Reader.ReadAsync(bound.Token);
            if (sensorsDie && slot == 8) Volatile.Write(ref isOver, true);
            _clock.Advance(HalfSecond);
            if (slot % 6 == 0) await read.Reader.ReadAsync(bound.Token);
        }

        await run.WaitAsync(bound.Token);

        Assert.Multiple(() =>
        {
            Assert.That(packets.Select(packet => packet.Number), Is.EqualTo(Enumerable.Range(1, packetsExpected)));
            Assert.That(captures.Last(), Is.EqualTo(began.AddSeconds(packetsExpected * 3)));
            Assert.That(packets.Where(packet => packet.IsFinalCheck), Is.EqualTo(new[] { packets.Last() }));
            Assert.That((burst.Tally.MissedCheckpoints, burst.Tally.DroppedPackets), Is.EqualTo((0, 0)));
        });

        /// <summary>Notes when each still was asked for.</summary>
        Task<EyePhoto?> CaptureAsync(CancellationToken stop)
        {
            captures.Add(_clock.GetUtcNow());
            return Task.FromResult<EyePhoto?>(TakeStill());
        }

        /// <summary>The person may move out of view and come back during the check.</summary>
        Task<VisitSighting> ObserveAsync(EyePhoto still, CancellationToken stop)
        {
            var seconds = (still.TakenAt!.Value - began).TotalSeconds;
            var isThere = !losesSight || seconds <= 3 || (reacquired && seconds is >= 5 and <= 6);
            observed.Writer.TryWrite(true);
            return Task.FromResult(new VisitSighting(isThere ? VisitSubject.Person : VisitSubject.Absent,
                still.AskedAt!.Value));
        }

        /// <summary>Makes the packet's order visible to the test before it moves time again.</summary>
        Task ReadAsync(VisitPacket packet, CancellationToken stop)
        {
            packets.Add(packet);
            read.Writer.TryWrite(packet.Number);
            return Task.CompletedTask;
        }
    }

    /// <summary>One still, asked for now.</summary>
    private EyePhoto TakeStill() =>
        new(new byte[8], "") { TakenAt = _clock.GetUtcNow(), AskedAt = _clock.GetTimestamp() };
}
