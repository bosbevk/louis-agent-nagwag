using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets;

/// <summary>What a camera slower than half a second does to the checkpoints: none is jumped over.</summary>
public sealed class VisitPacketPaceTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>
    /// However long a still takes, the one after a passed checkpoint settles it, and the burst ends where it is told
    /// to. The event is over at 4 seconds, so the second checkpoint is the last.
    /// </summary>
    [TestCase(300, 6300)]
    [TestCase(700, 7000)]
    [TestCase(1100, 7700)]
    [TestCase(1300, 7800)]
    public async Task ASlowStill_NeverJumpsOverACheckpoint(int captureTakes, int endsAt)
    {
        var played = await PlayAsync(8, _ => captureTakes, at => at < TimeSpan.FromSeconds(6));

        Assert.Multiple(() =>
        {
            Assert.That(played.Packets.Select(packet => packet.Number), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(played.Packets.Select(packet => packet.IsFinalCheck), Is.EqualTo(new[] { false, true }));
            Assert.That(played.Asked, Is.EqualTo(2));
            Assert.That(played.Took, Is.EqualTo(TimeSpan.FromMilliseconds(endsAt)));
            Assert.That(played.Missed, Is.Zero);
        });
    }

    /// <summary>The last checkpoint is settled too when the still before it ran past it.</summary>
    [Test]
    public async Task AStillThatRunsPastTheLastCheckpoint_LeavesItToTheNextOne()
    {
        var played = await PlayAsync(1, still => still == 6 ? 900 : 0, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(played.Packets.Single().Earlier, Has.None.Null);
            Assert.That(played.Packets.Single().Current.At - VisitPacketClockBegan, Is.EqualTo(Seconds(3.4)));
            Assert.That(played.Missed, Is.Zero);
        });
    }

    /// <summary>
    /// One still that takes seven seconds passes two checkpoints. The next one can be only the later one's, so the
    /// earlier is missed, and none of the old stills is passed off as belonging to it.
    /// </summary>
    [Test]
    public async Task AStillThatPassesTwoCheckpoints_MissesTheEarlierOne()
    {
        var played = await PlayAsync(3, still => still == 2 ? 7000 : 0, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(played.Packets.Select(packet => packet.Number), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(played.Packets[0].Earlier, Is.All.Null);
            Assert.That(played.Missed, Is.EqualTo(1));
            Assert.That(played.Asked, Is.EqualTo(2));
        });
    }

    private static DateTimeOffset VisitPacketClockBegan => new VisitPacketClock().GetUtcNow();

    private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    /// <summary>Plays one burst on a clock that each still moves by the time it takes, in milliseconds.</summary>
    private static async Task<Played> PlayAsync(int checkpoints, Func<int, int> stillTakes, Func<TimeSpan, bool> goesOn)
    {
        var clock = new VisitPacketClock();
        var began = clock.GetUtcNow();
        var packets = new List<VisitPacket>();
        var read = Channel.CreateUnbounded<int>();
        var (stills, asked, waitedFor) = (0, 0, 0);
        using var bound = new CancellationTokenSource(Bound);

        using var burst = clock.MakeBurst(bound.Token);
        var run = new VisitPacketWatch(clock).RunAsync(checkpoints, CaptureAsync, ReadAsync, burst, Continues);
        await clock.RunOutAsync(run, bound.Token);

        return new Played(packets, asked, clock.GetUtcNow() - began, burst.Tally.MissedCheckpoints);

        /// <summary>
        /// Takes its time, and is as old as its ask. The packet before it was read by then, so none is dropped.
        /// </summary>
        async Task<EyePhoto?> CaptureAsync(CancellationToken stop)
        {
            for (; waitedFor < asked; waitedFor++) await read.Reader.ReadAsync(stop).ConfigureAwait(false);
            var at = clock.GetUtcNow();
            clock.Advance(TimeSpan.FromMilliseconds(stillTakes(++stills)));
            return new EyePhoto(new byte[8], "") { TakenAt = at };
        }

        /// <summary>Keeps each packet.</summary>
        Task ReadAsync(VisitPacket packet, CancellationToken stop)
        {
            packets.Add(packet);
            read.Writer.TryWrite(packet.Number);
            return Task.CompletedTask;
        }

        /// <summary>Counts how often it is asked whether the event goes on.</summary>
        bool Continues()
        {
            asked++;
            return goesOn(clock.GetUtcNow() - began);
        }
    }

    /// <summary>How a burst went.</summary>
    private sealed record Played(IReadOnlyList<VisitPacket> Packets, int Asked, TimeSpan Took, int Missed);
}
