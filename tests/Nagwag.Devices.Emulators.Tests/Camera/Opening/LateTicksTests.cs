using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Opening;

/// <summary>
/// A computer so busy that the pretend camera's timer comes late. A real camera keeps its own beat then, so the
/// pretend one leaves out no picture either.
/// </summary>
public sealed class LateTicksTests
{
    /// <summary>Each tick at these milliseconds sends what was due by then, with the time it was due at.</summary>
    [TestCase("500,1000,1500", "500,1000,1500")]
    [TestCase("500,1700,1701,2000", "500,1000,1500,2000")]
    [TestCase("499,1003", "499,1000")]
    public async Task ALateTick_LeavesNoPictureOut(string ticks, string taken)
    {
        var clock = new HandTickedClock();
        var opening = new PretendCamera { Clock = clock }
            .OpenAsync(SteadyMoment.After(TimeSpan.FromHours(1), clock), CancellationToken.None);

        foreach (var at in ticks.Split(',')) clock.TickAt(int.Parse(at));
        var held = await opening.WaitAsync(TimeSpan.FromSeconds(5));
        await held.LetGoAsync(LetGoWhy.Asked);

        List<double> times = [];
        await foreach (var picture in held.ReadPicturesAsync(CancellationToken.None))
            times.Add((picture.TakenAtUtc - DateTimeOffset.UnixEpoch).TotalMilliseconds);
        Assert.That(string.Join(',', times), Is.EqualTo(taken));
    }

    /// <summary>A clock whose time a test sets, and whose repeating timer comes only when a test says so.</summary>
    private sealed class HandTickedClock : TimeProvider
    {
        private long _now;
        private Action? _tick;

        /// <inheritdoc />
        public override long TimestampFrequency => 1000;

        /// <inheritdoc />
        public override long GetTimestamp() => _now;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(_now);

        /// <summary>The timer comes at this millisecond.</summary>
        public void TickAt(long now)
        {
            _now = now;
            _tick!();
        }

        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (period > TimeSpan.Zero) _tick = () => callback(state);
            return new SilentTimer();
        }
    }

    /// <summary>A timer that never comes by itself.</summary>
    private sealed class SilentTimer : ITimer
    {
        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        /// <inheritdoc />
        public void Dispose()
        {
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
