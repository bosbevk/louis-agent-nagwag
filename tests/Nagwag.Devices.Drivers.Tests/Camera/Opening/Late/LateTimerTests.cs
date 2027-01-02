using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Holding;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening.Late;

/// <summary>
/// A computer so busy that the timer of a held camera comes late. A word that comes after the camera's moment then
/// closes it, and never gives it more time.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class LateTimerTests
{
    /// <summary>How long a bounded wait here may take at most, in real time.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>Its moment went by unseen, and then its owner wants it for another ten seconds.</summary>
    [Test]
    public async Task AWordAfterItsMoment_ClosesIt()
    {
        var clock = new TimerlessClock();
        var camera = new OneProgram();
        var held = new HeldCamera(camera, null!, _ => { }, (_, _) => { }, _ => { }, clock);
        var first = held.HoldOn(SteadyMoment.After(TimeSpan.FromSeconds(2), clock));

        clock.Seconds = 3;
        var second = held.HoldOn(SteadyMoment.After(TimeSpan.FromSeconds(10), clock));
        var end = await held.Ended.WaitAsync(Patience);

        Assert.That((first, second), Is.EqualTo((true, false)));
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Silence)));
        Assert.That(camera.Closings, Is.EqualTo(1));
    }

    /// <summary>Its owner was silent for over five seconds, and speaks again before the camera has noticed.</summary>
    [Test]
    public async Task AWordAfterTooLongASilence_ClosesIt()
    {
        var clock = new TimerlessClock();
        var held = new HeldCamera(new OneProgram(), null!, _ => { }, (_, _) => { }, _ => { }, clock);
        var until = SteadyMoment.After(TimeSpan.FromSeconds(60), clock);
        held.HoldOn(until);

        clock.Seconds = 6;
        var isHeld = held.HoldOn(until);
        var end = await held.Ended.WaitAsync(Patience);

        Assert.That(isHeld, Is.False);
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Silence)));
    }

    /// <summary>A camera whose program ends as soon as it is asked to.</summary>
    private sealed class OneProgram : IOpensForAHolder
    {
        /// <summary>How often it was asked to close.</summary>
        public int Closings { get; private set; }

        /// <summary>Never asked here.</summary>
        public Task<CameraStill> OpenAsync(IPictureHolder holder, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <summary>Tells its holder at once that the program is gone.</summary>
        public Task CloseAsync(IPictureHolder holder)
        {
            Closings++;
            holder.HearTheEnd(null, null);
            return Task.CompletedTask;
        }
    }

    /// <summary>A clock a test sets, whose timers never come.</summary>
    private sealed class TimerlessClock : TimeProvider
    {
        /// <summary>The steady seconds since it began.</summary>
        public long Seconds { get; set; }

        /// <inheritdoc />
        public override long TimestampFrequency => 1;

        /// <inheritdoc />
        public override long GetTimestamp() => Seconds;

        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            new NoTimer();
    }

    /// <summary>A timer that takes every time and never comes.</summary>
    private sealed class NoTimer : ITimer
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
