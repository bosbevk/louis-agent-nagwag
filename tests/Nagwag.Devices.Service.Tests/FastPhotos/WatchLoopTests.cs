using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Control;

namespace Nagwag.Devices.Service.Tests.FastPhotos;

/// <summary>What the loop does when a look breaks: it closes the camera and looks again.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WatchLoopTests
{
    /// <summary>
    /// A look breaks while the camera is open, and so do the telling of its photos and the log. The camera closes, the
    /// loop goes on, and once nothing is broken the camera opens again.
    /// </summary>
    [Test]
    public async Task ALookThatBreaksInEveryWay_ClosesTheCamera_AndTheNextLookWorks()
    {
        using var rig = new WatchedRig();
        var clock = new BreakableClock(rig.Clock);
        var lease = new WatchLease(clock);
        var register = new HealthRegister(DeviceProfile.Camera, [], NullLogger<HealthRegister>.Instance);
        var conditions = new EyeConditions(new ShownWarmth(WarmthStage.Normal), register, rig.States,
            CallPermissions.Camera);
        var photos = new WatchPhotos(rig.Kept.Pictures, new WatchSenses(lease), conditions, rig.Worker);
        using var loop = new WatchLoop(lease, conditions, rig.States, rig.Watched, new HeldPhotos(photos, clock),
            new SlowedPhotos(null!, photos, clock), rig.Signal, rig.Clock, new BrokenLogger());
        rig.Signal.Open();
        await loop.StartAsync(CancellationToken.None);
        await AskUntilOpenedAsync(times: 1);

        clock.IsBroken = true;
        await ControllerRig.UntilAsync(() =>
        {
            rig.Pass(0.5);
            return rig.Camera.Closings == 1 || loop.ExecuteTask!.IsCompleted;
        }, "the closing");
        clock.IsBroken = false;

        Assert.That(loop.ExecuteTask!.IsCompleted, Is.False, "the loop ended");
        await AskUntilOpenedAsync(times: 2);
        await loop.StopAsync(CancellationToken.None);

        Task AskUntilOpenedAsync(int times) => ControllerRig.UntilAsync(() =>
        {
            lease.Read(new PresenceReply(new RadarReading(true, 3), new HeatReading(true), [], [], []));
            lease.Renew();
            rig.Pass(0.5);
            return rig.Camera.Openings == times && rig.Watched.WhyNone is null;
        }, "the open camera");
    }

    /// <summary>The steady time of another clock, which a test can break.</summary>
    private sealed class BreakableClock(TimeProvider clock) : TimeProvider
    {
        /// <summary>Whether asking for the time fails.</summary>
        public bool IsBroken { get; set; }

        /// <inheritdoc />
        public override long TimestampFrequency => clock.TimestampFrequency;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => clock.GetUtcNow();

        /// <inheritdoc />
        public override long GetTimestamp() =>
            IsBroken ? throw new InvalidOperationException() : clock.GetTimestamp();
    }

    /// <summary>A log that fails each warning.</summary>
    private sealed class BrokenLogger : ILogger<WatchLoop>
    {
        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel is LogLevel.Warning) throw new IOException();
        }
    }
}
