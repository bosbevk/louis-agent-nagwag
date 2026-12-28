using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Lights;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;
using static Nagwag.Devices.Service.Tests.Control.Lights.ControllerLightsTests;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// The scene read the controller's lights wait on: a module that fails marks itself down and brings Fault, any other
/// failure is one warning, and a read that hangs past its Verification keeps the camera until it really ends, while
/// the controller's decision has long stopped waiting and its late answer lights nothing.
/// </summary>
public sealed class SceneReadTests
{
    private const string Error = "the frame came back empty";

    private ControllerRig? _rig;

    /// <summary>No rig until a test starts one.</summary>
    [SetUp]
    public void SetUp() => _rig = null;

    /// <summary>The controller stops and the lights go with it.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_rig is not null)
            await _rig.DisposeAsync();
    }

    /// <summary>
    /// A module that fails at the scene read marks the camera module down and brings Fault, the lights left off,
    /// with no line of the controller's own.
    /// </summary>
    [Test]
    public async Task AModuleFailedAtTheSceneRead_BringsFault_WithNoLineOfItsOwn()
    {
        var camera = new PretendCamera { Scene = SceneLight.Dark };
        var rig = await StartAsync(camera);
        await UntilWatchingsOffAsync(rig);
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault));

        await DecideAsync(rig).WaitAsync(Patience);
        await rig.UntilAsync(Fault);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
            Assert.That(ModuleOf(rig).Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(rig.LightsLogger.Lines, Is.Empty);
            Assert.That(rig.ScenesLogger.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A module marked down while the scene read still hangs brings Fault, which ends Verification before the read
    /// comes back: the module's own mark-down says why, so the lights add no line of their own and stay off.
    /// </summary>
    [Test]
    public async Task AModuleMarkedDownDuringTheSceneRead_EndsVerification_WithNoLineOfItsOwn()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        await UntilWatchingsOffAsync(rig);
        var deciding = DecideAsync(rig);
        await camera.Reached.WaitAsync(Patience);

        // The read is still held as the decision ends, so only the Fault the mark-down brings can have ended it.
        rig.Register.MarkDown(DevicePart.CameraModule, PartReason.HardwareFault);
        await deciding.WaitAsync(Patience);
        await rig.UntilAsync(Fault);
        camera.Answer(SceneLight.Dark);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(rig.LightsLogger.Lines, Is.Empty);
            Assert.That(rig.ScenesLogger.Lines, Is.Empty);
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A software failure at the scene read leaves the lights off and the module ok, with one warning.
    /// </summary>
    [Test]
    public async Task ASoftwareFailureAtTheSceneRead_IsOneWarning()
    {
        var camera = new HeldSceneCamera();
        camera.Fail(new InvalidOperationException(Error));
        var rig = await StartAsync(camera);
        await UntilWatchingsOffAsync(rig);

        await DecideAsync(rig).WaitAsync(Patience);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(rig.ScenesLogger.Lines, Is.EqualTo(new[] { Warning() }));
            Assert.That(rig.LightsLogger.Lines, Is.Empty);
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
            Assert.That(ModuleOf(rig), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// A read whose warning can't be written still frees the camera, so the next job on the camera takes it.
    /// </summary>
    [Test]
    public void AWarningThatThrows_StillFreesTheCamera()
    {
        using var states = new CameraStates(TimeProvider.System);
        var work = new CameraWork(states, TimeProvider.System);
        var camera = new HeldSceneCamera();
        camera.Fail(new InvalidOperationException(Error));
        var logger = new FailingLogger<SceneReads>();
        var scenes = new SceneReads(camera, work, LonePartCalls.Create(), Options.Create(new CameraOptions()), logger);
        var ticket = states.Ticket;
        Assert.That(async () => await scenes.ReadAsync(ticket, CancellationToken.None, CancellationToken.None),
            Throws.InvalidOperationException);

        var next = work.TakeWhenFreeAsync(CameraJob.ReadScene, ticket, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => (await next.WaitAsync(Patience)).Dispose(), Throws.Nothing);
            Assert.That(logger.Tries, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A scene read that hangs, deaf to its token, while a caller lights the lights: Watching's off darkens them before
    /// the read returns, and the read's late dark lights nothing.
    /// </summary>
    [Test]
    public async Task AHungSceneRead_NeverHoldsBackWatchingsOff()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        var visit = await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);
        await rig.Turn!.SwitchAsync(LightsRequester.Caller, LightsOutput.On, rig.States.Ticket, CancellationToken.None);

        await rig.WatchAgainAsync(visit);
        await UntilAsync(() => !rig.Lights!.Hardware.IsLit, "Watching's off");
        camera.Answer(SceneLight.Dark);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
            Assert.That(rig.LightsLogger.Lines,
                Is.EqualTo(new[] { Line(ControllerMessage.VerificationEndedBeforeScene) }));
        });
    }

    /// <summary>
    /// In Detection, which lets a capture in where Watching refuses it first, a caller's capture is refused busy while
    /// the read of an ended Verification still hangs, and let in once the read really ends.
    /// </summary>
    [Test]
    public async Task InDetection_ACallersCaptureIsRefusedBusy_UntilTheReadEnds()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        var visit = await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);

        rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await rig.UntilAsync(Recovery);
        await rig.WakeAsync();
        var refused = !rig.Work.TryTake(CameraJob.Capture, rig.States.Ticket, CancellationToken.None, out _,
            out var refusal);
        camera.Answer(SceneLight.Dark);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.True);
            Assert.That(refusal?.Words, Is.EqualTo(MessageText.Template(CameraToolMessage.CameraReadingScene)));
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A read that ends after its Verification frees the camera and reports once: a module's fault marks the module
    /// down and brings Fault, a software failure is one warning, and a cancellation says nothing.
    /// </summary>
    [TestCase(EndOfRead.ModuleFault)]
    [TestCase(EndOfRead.SoftwareFailure)]
    [TestCase(EndOfRead.Cancellation)]
    public async Task AReadEndingAfterVerification_FreesTheCameraAndReportsOnce(EndOfRead end)
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        var visit = await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);
        rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await rig.UntilAsync(Recovery);
        // Recovery is set before Verification's lease is cut, so the read ends only once the lights have said so.
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The lights' line");

        End(camera, end);
        await UntilAsync(() => end != EndOfRead.ModuleFault || rig.States.Current == Fault, "Fault");
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(rig.ScenesLogger.Lines,
                Is.EqualTo(end == EndOfRead.SoftwareFailure ? new[] { Warning() } : []));
            Assert.That(rig.LightsLogger.Lines,
                Is.EqualTo(new[] { Line(ControllerMessage.VerificationEndedBeforeScene) }));
            Assert.That(ModuleOf(rig).Condition,
                Is.EqualTo(end == EndOfRead.ModuleFault ? PartCondition.Unavailable : PartCondition.Ok));
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A read that fails after its Verification ended leaves no task faulted with nobody to see it: the failure is
    /// seen by the read's own end, and the wait the decision gave up on ends as cancelled.
    /// </summary>
    [TestCase(EndOfRead.ModuleFault)]
    [TestCase(EndOfRead.SoftwareFailure)]
    public async Task AReadFailingAfterVerification_LeavesNoFailureUnseen(EndOfRead end)
    {
        var failure = FailureOf(end);
        var unseen = new List<Exception>();
        EventHandler<UnobservedTaskExceptionEventArgs> record = (_, e) =>
        {
            lock (unseen)
                unseen.AddRange(e.Exception.Flatten().InnerExceptions.Where(inner => ReferenceEquals(inner, failure)));
        };
        TaskScheduler.UnobservedTaskException += record;
        try
        {
            var camera = new HeldSceneCamera();
            var rig = await StartAsync(camera);
            var visit = await rig.VerifyAsync();
            await camera.Reached.WaitAsync(Patience);
            rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
            await rig.UntilAsync(Recovery);
            // The lights' line comes only once the decision has given up its wait, so the read then fails with nobody
            // waiting.
            await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The lights' line");

            camera.Fail(failure);
            await UntilAsync(() => end != EndOfRead.ModuleFault || rig.States.Current == Fault, "Fault");
            await UntilAsync(() => CameraIsFree(rig), "The camera freed");
            await CollectAsync();

            Assert.That(Copy(unseen), Is.Empty);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= record;
        }
    }

    /// <summary>
    /// A scene read that hangs past the capture's deadline marks the module down as driver_timed_out, its call's own
    /// warning the record, and the read writes no warning of its own.
    /// </summary>
    [Test]
    public async Task AReadPastItsDeadline_MarksTheModuleDown_WithNoWarning()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);

        await rig.PassTimeUntilAsync(() => ModuleOf(rig).Reason == PartReason.DriverTimedOut, "The module's mark-down",
            new CameraOptions().CaptureDeadline * 2);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");

        Assert.Multiple(() =>
        {
            Assert.That(ModuleOf(rig),
                Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable,
                    PartReason.DriverTimedOut)));
            Assert.That(rig.ScenesLogger.Lines, Is.Empty);
        });
    }

    /// <summary>A Verification ended before the read's dark answer never lights the lights.</summary>
    [Test]
    public async Task AVerificationEndedBeforeTheDarkAnswer_NeverLights()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        var visit = await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);

        await rig.WatchAgainAsync(visit);
        camera.Answer(SceneLight.Dark);
        await UntilAsync(() => CameraIsFree(rig), "The camera freed");
        // The lights' work runs one task after another, so this off comes only once the decision before it has ended.
        await UntilAsync(() => rig.TurnLogger.Lines.Count(line => line.Text == OffText) == 2, "Watching's off");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Lights!.Hardware.IsLit, Is.False);
            Assert.That(rig.TurnLogger.Lines.Select(line => line.Text), Has.None.Contains(" on,"));
        });
    }

    /// <summary>
    /// A read still hanging at the program's stop lets the controller stop at once, and no line is written twice.
    /// </summary>
    [Test]
    public async Task AReadHangingAtTheStop_LetsTheControllerStop()
    {
        var camera = new HeldSceneCamera();
        var rig = await StartAsync(camera);
        await rig.VerifyAsync();
        await camera.Reached.WaitAsync(Patience);

        _rig = null;
        await rig.DisposeAsync().AsTask().WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Running?.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            Assert.That(rig.LightsLogger.Lines, Is.Empty);
            Assert.That(rig.ScenesLogger.Lines, Is.Empty);
        });
    }

    /// <summary>How a held read ends.</summary>
    public enum EndOfRead
    {
        /// <summary>The camera module fails.</summary>
        ModuleFault,

        /// <summary>The software fails, with no part at fault.</summary>
        SoftwareFailure,

        /// <summary>The read ends as cancelled.</summary>
        Cancellation
    }

    /// <summary>A controller fitted with ok lights, on this camera, watching.</summary>
    private async Task<ControllerRig> StartAsync(ICamera camera)
    {
        _rig = await WithLightsAsync(camera);
        await _rig.StartWatchingAsync();
        return _rig;
    }

    /// <summary>
    /// Starts a Verification's decision under the lease of the state the camera is in now, and hands it back, so a test
    /// waits for the decision's own end.
    /// </summary>
    private static Task DecideAsync(ControllerRig rig)
    {
        var ticket = rig.States.Ticket with { State = Verification };
        return rig.LightsOutsideTheController().Enter(Verification, ticket, CancellationToken.None);
    }

    /// <summary>
    /// Waits for the off the start's Watching writes, so the controller's own lights have nothing left to do.
    /// </summary>
    private static Task UntilWatchingsOffAsync(ControllerRig rig) =>
        UntilAsync(() => rig.TurnLogger.Lines.Any(line => line.Text == OffText), "Watching's off");

    /// <summary>Ends the held read this way.</summary>
    private static void End(HeldSceneCamera camera, EndOfRead end)
    {
        if (end == EndOfRead.Cancellation)
            camera.Cancel();
        else
            camera.Fail(FailureOf(end));
    }

    /// <summary>The failure a held read ends with, for a module's fault or a software failure.</summary>
    private static Exception FailureOf(EndOfRead end) => end == EndOfRead.ModuleFault
        ? new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault)
        : new InvalidOperationException(Error);

    /// <summary>
    /// Collects the garbage a few times, a little apart, so a faulted task nobody holds is finalised and reported
    /// even when the read's last continuation ends a moment after the test saw the camera freed.
    /// </summary>
    private static async Task CollectAsync()
    {
        for (var round = 0; round < 5; round++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100));
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>The failures seen so far, copied under the lock the finaliser's handler adds them under.</summary>
    private static Exception[] Copy(List<Exception> unseen)
    {
        lock (unseen)
            return [.. unseen];
    }

    /// <summary>The scene read's one warning for a software failure in Verification.</summary>
    private static (LogLevel, string) Warning()
    {
        var failed = new LightsWorkFailedHoles(Verification, DiagnosticText.From(new InvalidOperationException(Error)));
        return (LogLevel.Warning, MessageText.Format(ControllerMessage.LightsWorkFailed, failed));
    }

    /// <summary>Whether a caller's capture would find the camera free now; one that does frees it again.</summary>
    private static bool CameraIsFree(ControllerRig rig)
    {
        if (!rig.Work.TryTake(CameraJob.Capture, rig.States.Ticket, CancellationToken.None, out var joined, out _))
            return false;

        joined.Dispose();
        rig.Work.Free();
        return true;
    }

    /// <summary>The camera module's health as the register holds it now.</summary>
    private static PartHealth ModuleOf(ControllerRig rig) =>
        rig.Register.Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>The words the turn writes for the controller's off, whatever its level.</summary>
    private static string OffText =>
        LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off, LightsRequester.Controller).Text;

    /// <summary>How long a test waits, in real time, for a held call to be reached.</summary>
    private static TimeSpan Patience => TimeSpan.FromSeconds(10);
}
