using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// A camera stuck on its port holds no caller past its own deadline: each answers at it and not a tick before, the
/// part it asked is marked down as timed out, and a presence read asked meanwhile still answers on time. A caller
/// who cancels keeps the camera busy until the driver's call ends, its deadline at most.
/// </summary>
public class CameraDeadlineTests
{
    /// <summary>How long a test waits, in real time, for what should already have happened.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A short real wait, in which a call no longer held would have answered.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    /// <summary>The smallest step the clock can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private HangingCameraRig? _rig;

    /// <summary>No rig until a test starts one.</summary>
    [SetUp]
    public void SetUp() => _rig = null;

    /// <summary>Lets every held call go and lets the rig go.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_rig is not null)
            await _rig.DisposeAsync();
    }

    /// <summary>
    /// Each caller of a hanging camera answers at its own deadline and not a tick before, marks the parts it asked down
    /// as driver_timed_out and leaves the camera's other part as it was, and holds up no presence read made while it
    /// hangs.
    /// </summary>
    [TestCase(CameraCaller.Capture)]
    [TestCase(CameraCaller.Aim)]
    [TestCase(CameraCaller.SceneRead)]
    [TestCase(CameraCaller.ControllerTurn)]
    [TestCase(CameraCaller.Qualification)]
    [TestCase(CameraCaller.Stop)]
    public async Task EveryCameraCaller_AnswersWithinItsDeadline_WithAHangingPort(CameraCaller caller)
    {
        var rig = _rig = await HangingCameraRig.StartAsync();
        await rig.Register.RefreshAsync(CancellationToken.None);
        var before = rig.Register.Parts.ToArray();
        rig.Camera.Calls.Hold();

        var call = Start(rig, caller, CancellationToken.None);
        await UntilAsync(() => rig.Camera.Calls.Reached == 2, "The camera's call");
        var presence = rig.ReadPresenceAsync();
        var presenceOnTime = await Task.WhenAny(presence, Task.Delay(Patience)) == presence;
        rig.Clock.Advance(DeadlineOf(caller) - Tick);
        await Task.Delay(Moment);
        var heldUntilTheDeadline = !call.IsCompleted;
        rig.Clock.Advance(Tick);
        var answered = await Task.WhenAny(call, Task.Delay(Patience)) == call;
        var asked = rig.Register.Parts.Where(health => PartsOf(caller).Contains(health.Part));
        var left = rig.Register.Parts.Where(health => IsTheOtherCameraPart(caller, health.Part));

        Assert.Multiple(() =>
        {
            Assert.That(heldUntilTheDeadline, Is.True, "The call answered before its deadline.");
            Assert.That(answered, Is.True, "The call didn't answer at its deadline.");
            Assert.That(asked, Is.EquivalentTo(PartsOf(caller).Select(TimedOut)));
            Assert.That(left, Is.EquivalentTo(before.Where(health => IsTheOtherCameraPart(caller, health.Part))));
            Assert.That(presenceOnTime, Is.True, "The presence read was held up.");
            Assert.That(presence.IsCompletedSuccessfully, Is.True);
        });
    }

    /// <summary>
    /// A camera call whose caller cancels, while the driver ignores the cancellation, keeps the camera busy until the
    /// driver's call ends: a capture asked meanwhile is refused, and once the call ends the camera is free.
    /// </summary>
    [TestCase(CameraCaller.Capture)]
    [TestCase(CameraCaller.Aim)]
    [TestCase(CameraCaller.SceneRead)]
    [TestCase(CameraCaller.ControllerTurn)]
    public async Task ACancelledCameraCall_KeepsTheCameraBusy_UntilTheDriversCallEnds(CameraCaller caller)
    {
        var rig = _rig = await HangingCameraRig.StartAsync();
        rig.Camera.Calls.Hold();
        using var cancel = new CancellationTokenSource();
        var call = Start(rig, caller, cancel.Token);
        await UntilAsync(() => rig.Camera.Calls.Reached == 1, "The camera's call");

        await cancel.CancelAsync();
        await rig.Camera.CancellationHeard.WaitAsync(Patience);
        await Task.Delay(Moment);
        var busyWhileTheDriverIsInTheCall = !rig.CameraIsFree();
        rig.Camera.Calls.LetGo();
        await UntilAsync(rig.CameraIsFree, "The camera freed once the driver's call ended");
        await CaughtAsync(call);

        Assert.That(busyWhileTheDriverIsInTheCall, Is.True, "The camera was freed while the driver was in its call.");
    }

    /// <summary>
    /// A cancelled camera call whose driver ignores the cancellation keeps the camera until its deadline and not a tick
    /// longer: then the camera is free, the part asked is driver_timed_out, and the next call for that part is refused
    /// without reaching the driver while the first is still in it.
    /// </summary>
    [TestCase(CameraCaller.Capture)]
    [TestCase(CameraCaller.Aim)]
    [TestCase(CameraCaller.SceneRead)]
    [TestCase(CameraCaller.ControllerTurn)]
    public async Task ACancelledCameraCall_PastItsDeadline_FreesTheCamera_AndFencesItsPart(CameraCaller caller)
    {
        var rig = _rig = await HangingCameraRig.StartAsync();
        rig.Camera.Calls.Hold();
        using var cancel = new CancellationTokenSource();
        var call = Start(rig, caller, cancel.Token);
        await UntilAsync(() => rig.Camera.Calls.Reached == 1, "The camera's call");

        await cancel.CancelAsync();
        await rig.Camera.CancellationHeard.WaitAsync(Patience);
        rig.Clock.Advance(DeadlineOf(caller) - Tick);
        await Task.Delay(Moment);
        var busyUntilTheDeadline = !rig.CameraIsFree();
        rig.Clock.Advance(Tick);
        await UntilAsync(rig.CameraIsFree, "The camera freed at the deadline");
        await CaughtAsync(call);
        var asked = rig.Register.Parts.Single(health => health.Part == PartsOf(caller).Single());
        var refusal = await CaughtAsync(SamePartAgainAsync(rig, caller));

        Assert.Multiple(() =>
        {
            Assert.That(busyUntilTheDeadline, Is.True, "The camera was freed before the deadline.");
            Assert.That(asked, Is.EqualTo(TimedOut(asked.Part)));
            Assert.That(refusal, Is.Not.Null, "The next call for the same part wasn't refused.");
            Assert.That(rig.Camera.Calls.Reached, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A camera health check that hangs ends the refresh at the check's deadline and not a tick before, the camera's
    /// parts as they stood and unseen, while a presence read answers on time; a capture asked meanwhile is refused
    /// without reaching the camera, and the module is then driver_timed_out.
    /// </summary>
    [Test]
    public async Task AHungCameraHealthCheck_EndsTheRefreshAtItsDeadline_TheCameraUnseen_ACaptureRefusedTimedOut()
    {
        var rig = _rig = await HangingCameraRig.StartAsync();
        await rig.Register.RefreshAsync(CancellationToken.None);
        var reached = rig.Camera.Calls.Reached + 1;
        rig.Camera.Calls.Hold();

        var refresh = rig.Register.RefreshAsync(CancellationToken.None);
        await UntilAsync(() => rig.Camera.Calls.Reached == reached, "The camera's health check");
        var presence = rig.ReadPresenceAsync();
        var presenceOnTime = await Task.WhenAny(presence, Task.Delay(Patience)) == presence;
        rig.Clock.Advance(new HealthOptions().CheckDeadline - Tick);
        await Task.Delay(Moment);
        var heldUntilTheDeadline = !refresh.IsCompleted;
        rig.Clock.Advance(Tick);
        var ended = await Task.WhenAny(refresh, Task.Delay(Patience)) == refresh;
        var unseen = Unseen(rig);
        var moduleAfterTheCheck = PartOf(rig, DevicePart.CameraModule);
        await CaughtAsync(rig.CaptureAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(heldUntilTheDeadline, Is.True, "The refresh ended before the check's deadline.");
            Assert.That(ended, Is.True, "The refresh didn't end at the check's deadline.");
            Assert.That(presenceOnTime, Is.True, "The presence read was held up.");
            Assert.That(unseen, Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(moduleAfterTheCheck, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(PartOf(rig, DevicePart.CameraModule), Is.EqualTo(TimedOut(DevicePart.CameraModule)));
            Assert.That(rig.Camera.Calls.Reached, Is.EqualTo(reached));
        });
    }

    /// <summary>Each caller of the camera, by who asks and what for.</summary>
    public enum CameraCaller
    {
        /// <summary>A caller's picture, through the camera's tool.</summary>
        Capture,

        /// <summary>A caller's pan, through the camera's tool.</summary>
        Aim,

        /// <summary>The controller's read of the scene's light.</summary>
        SceneRead,

        /// <summary>The controller's own turn of the head.</summary>
        ControllerTurn,

        /// <summary>The start's qualification of the camera.</summary>
        Qualification,

        /// <summary>The device's own stop of the camera.</summary>
        Stop
    }

    /// <summary>Starts this caller's call to the camera, which this token may cancel.</summary>
    private static Task Start(HangingCameraRig rig, CameraCaller caller, CancellationToken token) => caller switch
    {
        CameraCaller.Capture => rig.CaptureAsync(token),
        CameraCaller.Aim => rig.AimAsync(token),
        CameraCaller.SceneRead => rig.ReadSceneAsync(token),
        CameraCaller.ControllerTurn => rig.TurnAsync(token),
        CameraCaller.Qualification => rig.QualifyAsync(),
        CameraCaller.Stop => rig.StopAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(caller), caller, null)
    };

    /// <summary>
    /// The controller's own call for the part this caller asked: a turn for the head, a read for the module.
    /// </summary>
    private static Task SamePartAgainAsync(HangingCameraRig rig, CameraCaller caller) =>
        PartsOf(caller).Single() == DevicePart.HeadPosition
            ? rig.TurnAsync(CancellationToken.None)
            : rig.ReadSceneAsync(CancellationToken.None);

    /// <summary>The deadline this caller is held to, at its setting's default.</summary>
    private static TimeSpan DeadlineOf(CameraCaller caller) => caller switch
    {
        CameraCaller.Capture or CameraCaller.SceneRead => new CameraOptions().CaptureDeadline,
        CameraCaller.Aim or CameraCaller.ControllerTurn => new CameraOptions().AimDeadline,
        CameraCaller.Qualification => new QualificationOptions().Deadline,
        CameraCaller.Stop => new OrderlyStopOptions().Deadline,
        _ => throw new ArgumentOutOfRangeException(nameof(caller), caller, null)
    };

    /// <summary>
    /// The parts this caller asks of the camera: the head for an aim, the module for a picture or a read, and both for
    /// the camera's qualification and its stop, which are for the whole camera.
    /// </summary>
    private static DevicePart[] PartsOf(CameraCaller caller) => caller switch
    {
        CameraCaller.Aim or CameraCaller.ControllerTurn => [DevicePart.HeadPosition],
        CameraCaller.Capture or CameraCaller.SceneRead => [DevicePart.CameraModule],
        _ => [.. ICamera.Parts]
    };

    /// <summary>Whether this is one of the camera's parts that this caller didn't ask.</summary>
    private static bool IsTheOtherCameraPart(CameraCaller caller, DevicePart part) =>
        ICamera.Parts.Contains(part) && !PartsOf(caller).Contains(part);

    /// <summary>A part marked down because a call to it missed its deadline.</summary>
    private static PartHealth TimedOut(DevicePart part) =>
        new(part, PartCondition.Unavailable, PartReason.DriverTimedOut);

    /// <summary>This part's health as the register holds it now.</summary>
    private static PartHealth PartOf(HangingCameraRig rig, DevicePart part) =>
        rig.Register.Parts.Single(health => health.Part == part);

    /// <summary>What the device's report says it can't see now, each monitor with the parts it misses.</summary>
    private static string[] Unseen(HangingCameraRig rig) =>
    [
        .. rig.Register.Report(rig.States.Current, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];

    /// <summary>What a call threw, waited for in real time, or nothing when it answered.</summary>
    private static async Task<Exception?> CaughtAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }

    /// <summary>Waits, in real time, until this holds, without moving the clock.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
