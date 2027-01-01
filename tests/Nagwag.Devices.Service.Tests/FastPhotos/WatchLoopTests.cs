using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.FastPhotos.StayingOn;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Kept;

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
        using var loop = LoopOver(rig, lease, clock);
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
            Ask(lease);
            rig.Pass(0.5);
            return rig.Camera.Openings == times && rig.Watched.WhyNone is null;
        }, "the open camera");
    }

    /// <summary>
    /// The camera fails to open, and the Eye's state ends the watch before the next look. The failure is told all the
    /// same, and as one.
    /// </summary>
    [Test]
    public async Task AnOpeningThatFailsJustBeforeTheWatchEnds_IsToldAsAFailure()
    {
        using var rig = new WatchedRig(new BrokenCamera());
        var lease = new WatchLease(rig.Clock);
        using var loop = LoopOver(rig, lease, rig.Clock);
        rig.Signal.Open();
        await loop.StartAsync(CancellationToken.None);
        await ControllerRig.UntilAsync(() =>
        {
            Ask(lease);
            if (rig.Watched.WhyNone is GapReason.CameraClosed) rig.Pass(0.5);
            return rig.Watched.WhyNone is GapReason.CameraFailed;
        }, "the failed opening");

        rig.States.TryChange(StateInput.RequiredLost(afterFirstCheck: true), out _);
        rig.States.TryChange(StateInput.FaultCleared(), out _);
        await ControllerRig.UntilAsync(() => Gaps().Count > 0, "the failure told");
        await loop.StopAsync(CancellationToken.None);

        Assert.That(Gaps().Select(gap => gap.Reason), Is.All.EqualTo(GapReason.CameraFailed));

        IReadOnlyList<(long First, long Last, GapReason Reason)> Gaps() =>
            [.. KeptScene.GapsIn(rig.Kept.Pictures.ReadAfter(null, 4))];
    }

    /// <summary>
    /// A whole watch over a camera that works: it opens, gives its photos, and closes by itself once nobody asks any
    /// more. Nothing after the first photo is told as missing.
    /// </summary>
    [Test]
    public async Task AWatchThatClosesAsItShould_LosesNothing()
    {
        using var rig = new WatchedRig();
        var lease = new WatchLease(rig.Clock);
        using var loop = LoopOver(rig, lease, rig.Clock, rig.Held);
        rig.Signal.Open();
        await loop.StartAsync(CancellationToken.None);
        await ControllerRig.UntilAsync(() =>
        {
            Ask(lease);
            rig.Pass(0.5);
            return rig.Camera.Openings == 1 && rig.Watched.WhyNone is null;
        }, "the open camera");

        var photos = 0;
        var newest = DateTimeOffset.MinValue;
        KeptNumber? readUpTo = null;
        List<GapReason> missing = [];
        while (rig.Camera.Closings == 0)
        {
            rig.Pass(0.5);
            await ControllerRig.UntilAsync(() => rig.Camera.Closings == 1 || HasThePhotoOfNow(), "the next photo");
        }

        await rig.UntilNoneBecauseAsync(GapReason.CameraClosed);
        for (var look = 0; look < 4; look++)
        {
            rig.Pass(0.5);
            await Task.Delay(20);
        }

        await loop.StopAsync(CancellationToken.None);

        while (HasANewPhoto())
        {
            // The last ones, which nobody has read yet.
        }

        Assert.That(photos, Is.GreaterThan(10));
        Assert.That(missing, Is.All.EqualTo(GapReason.CameraOpening));

        // An older photo still unread is not enough: the clock would run on ahead of whoever reads the camera, and
        // the watch would end long after the last photo that one has.
        bool HasThePhotoOfNow()
        {
            while (HasANewPhoto())
            {
                // Every one kept by now, up to the newest.
            }

            return newest > rig.Clock.GetUtcNow() - HeldPhotos.Pace;
        }

        bool HasANewPhoto()
        {
            rig.Kept.DrawNext();
            var group = rig.Kept.Pictures.ReadAfter(readUpTo, 1);
            readUpTo = group.ReadUpTo;
            photos += group.Pictures.Count;
            newest = group.Pictures.Select(picture => picture.Facts.TakenAtUtc).Append(newest).Max();
            missing.AddRange(group.Gaps.Select(gap => gap.Reason));
            return group.Pictures.Count > 0;
        }
    }

    /// <summary>
    /// The loop over this rig's camera, with this lease and the time as this clock has it. Without the rig's own picker
    /// of photos it has one that never gets any.
    /// </summary>
    private static WatchLoop LoopOver(WatchedRig rig, WatchLease lease, TimeProvider clock, HeldPhotos? held = null)
    {
        var register = new HealthRegister(DeviceProfile.Camera, [], NullLogger<HealthRegister>.Instance);
        var conditions = new EyeConditions(new ShownWarmth(WarmthStage.Normal), register, rig.States,
            CallPermissions.Camera);
        var photos = new WatchPhotos(rig.Kept.Pictures, new WatchSenses(lease), conditions, rig.Worker);
        return new WatchLoop(lease, conditions, rig.States, rig.Watched,
            new AlwaysOnCamera(isOn: false, clock), held ?? new HeldPhotos(photos, clock),
            new SlowedPhotos(null!, photos, clock), rig.Signal, rig.Clock, new BrokenLogger());
    }

    /// <summary>Somebody moves, and a program asks for the watch.</summary>
    private static void Ask(WatchLease lease)
    {
        lease.Read(new PresenceReply(new RadarReading(true, 3), new HeatReading(true), [], [], []), 0);
        lease.Renew();
    }

    /// <summary>A camera that never opens.</summary>
    private sealed class BrokenCamera : IStaysOpen
    {
        /// <inheritdoc />
        public bool CanStayOpen => true;

        /// <inheritdoc />
        public Task<IOpenCamera> OpenAsync(SteadyMoment until, CancellationToken cancellationToken) =>
            throw new PartFailedException(DevicePart.CameraModule, PartReason.NoResponse);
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
