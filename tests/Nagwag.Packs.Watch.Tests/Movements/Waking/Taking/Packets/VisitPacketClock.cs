using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets;

/// <summary>Lets a test wait until the capture loop has set its next alarm before moving time.</summary>
internal sealed class VisitPacketClock : FakeTimeProvider
{
    /// <summary>The longest a burst waits for its next still. Any longer alarm is a bound on something else.</summary>
    private static readonly TimeSpan LongestPause = TimeSpan.FromMilliseconds(500);

    private readonly Channel<TimeSpan> _alarms = Channel.CreateUnbounded<TimeSpan>();

    /// <summary>Signals when the next wait is ready.</summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        if (dueTime <= LongestPause) _alarms.Writer.TryWrite(dueTime);
        return timer;
    }

    /// <summary>A burst on this clock, with the time a turn has, that this stops as quiet would.</summary>
    public PacketBurst MakeBurst(CancellationToken stop) =>
        new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(30), this, stop, CancellationToken.None,
            new BurstStills(new EyePhoto(ReadOnlyMemory<byte>.Empty, ""), this));

    /// <summary>Waits before moving time to the next planned sample, and gives how far off that is.</summary>
    public async Task<TimeSpan> WaitForAlarmAsync(CancellationToken stop) =>
        await _alarms.Reader.ReadAsync(stop).ConfigureAwait(false);

    /// <summary>Moves time from alarm to alarm until this has ended.</summary>
    public async Task RunOutAsync(Task run, CancellationToken stop)
    {
        while (true)
        {
            var alarm = _alarms.Reader.WaitToReadAsync(stop).AsTask();
            await Task.WhenAny(run, alarm).ConfigureAwait(false);
            if (run.IsCompleted) break;

            Advance(await WaitForAlarmAsync(stop).ConfigureAwait(false));
        }

        await run.ConfigureAwait(false);
    }
}
