using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// The camera's controller and its lights, on the pretend camera and the real lights' driver over the pretend
/// hardware: off on entering Watching, on in Verification only when the lights were off and the scene is dark, never
/// switched or a scene read in any other state, and one line saying why for each Verification that changed nothing. The
/// controller never waits for its lights.
/// </summary>
public sealed class ControllerLightsTests
{
    /// <summary>The one alert a test asks the camera for, and clears.</summary>
    private readonly AlertRequestId _alertRequest = AlertRequestId.New();

    private PretendCamera _camera = null!;
    private ControllerRig _rig = null!;

    /// <summary>A controller fitted with ok lights, on a camera that finds the scene dark, watching.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _camera = new PretendCamera { Scene = SceneLight.Dark };
        _rig = await WithLightsAsync(_camera);
        await _rig.StartWatchingAsync();
    }

    /// <summary>The controller stops and the lights go with it.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// Lights the controller switched on in Verification are switched off as the camera watches again.
    /// </summary>
    [Test]
    public async Task EnteringWatching_SwitchesTheLightsOff()
    {
        var visit = await _rig.VerifyAsync();
        await UntilAsync(() => Hardware.IsLit, "The lights on");

        await _rig.WatchAgainAsync(visit);
        await UntilAsync(() => _rig.TurnLogger.Lines.Count(line => line == OffLine) == 2, "Watching's off");

        Assert.That(Hardware.IsLit, Is.False);
    }

    /// <summary>
    /// Watching's off, its switch held, still finishes once the camera has already left Watching, darkening the
    /// lights itself rather than by their inhibit.
    /// </summary>
    [Test]
    public async Task AQuickExitFromWatching_StillFinishesItsOff()
    {
        var visit = await _rig.VerifyAsync();
        await UntilAsync(() => Hardware.IsLit, "The lights on");
        var held = Hardware.Hold(LightsCall.Switch);
        await _rig.WatchAgainAsync(visit);
        await held.Reached.WaitAsync(Patience);

        await _rig.WakeAsync();
        held.Release();
        await UntilAsync(() => _rig.TurnLogger.Lines.Count(line => line == OffLine) == 2, "Watching's off");

        Assert.Multiple(() =>
        {
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(Hardware.IsInhibited, Is.False);
        });
    }

    /// <summary>Verification on a dark scene, the lights off, switches them on, and only the turn writes it.</summary>
    [Test]
    public async Task Verification_OnADarkScene_SwitchesTheLightsOn()
    {
        await _rig.VerifyAsync();

        await UntilAsync(() => _rig.TurnLogger.Lines.Contains(OnLine), "The controller's on");

        Assert.Multiple(() =>
        {
            Assert.That(Hardware.IsLit, Is.True);
            Assert.That(_rig.LightsLogger.Lines, Is.Empty);
            Assert.That(_camera.SceneReads, Is.EqualTo(1));
        });
    }

    /// <summary>A scene light enough, or one the camera can't judge, changes nothing, and says so once.</summary>
    [TestCase(SceneLight.Light, ControllerMessage.SceneLightEnough)]
    [TestCase(SceneLight.Unknown, ControllerMessage.SceneUnknown)]
    public async Task Verification_OnALightOrUnknownScene_ChangesNothing(SceneLight scene, ControllerMessage why)
    {
        _camera.Scene = scene;

        await _rig.VerifyAsync();
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines, Is.EqualTo(new[] { Line(why) }));
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(_camera.SceneReads, Is.EqualTo(1));
        });
    }

    /// <summary>Lights already on as Verification begins read no scene, change nothing, and say so once.</summary>
    [Test]
    public async Task LightsAlreadyOn_ReadNoScene()
    {
        var visit = await _rig.WakeAsync();
        await _rig.Lights!.Driver.TurnOnAsync(CancellationToken.None);

        await _rig.AcceptAsync(visit);
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.LightsAlreadyLit) }));
            Assert.That(Hardware.IsLit, Is.True);
            Assert.That(_camera.SceneReads, Is.Zero);
        });
    }

    /// <summary>
    /// Verification, Tracking, Recovery, Detection and Verification again, never through Watching: lit at the first
    /// entry, the lights stay on and the second reads no scene; left off, the second reads the scene once more.
    /// </summary>
    [TestCase(SceneLight.Dark, true, 1, ControllerMessage.LightsAlreadyLit)]
    [TestCase(SceneLight.Light, false, 2, ControllerMessage.SceneLightEnough)]
    public async Task VerificationAgain_NeverThroughWatching_ReadsTheSceneOnlyWhileOff(
        SceneLight scene, bool lit, int reads, ControllerMessage second)
    {
        _camera.Scene = scene;
        var visit = await _rig.VerifyAsync();
        await UntilAsync(() => Decisions() == 1, "The first entry's decision");

        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Confirmed));
        await _rig.UntilAsync(Tracking);
        var gone = new ControlInput.Made(StateInput.PresenceGone(drivingEventAccepted: true), _rig.States.Ticket);
        _rig.Queue.Write(gone);
        await _rig.UntilAsync(Recovery);
        await _rig.AcceptAsync(await _rig.WakeAsync());
        await UntilAsync(() => Decisions() == 2, "The second entry's decision");

        Assert.Multiple(() =>
        {
            Assert.That(_camera.SceneReads, Is.EqualTo(reads));
            Assert.That(Hardware.IsLit, Is.EqualTo(lit));
            Assert.That(_rig.LightsLogger.Lines[^1], Is.EqualTo(Line(second)));
            Assert.That(_rig.TurnLogger.Lines.Count(line => line == OnLine), Is.EqualTo(lit ? 1 : 0));
        });
    }

    /// <summary>
    /// Each of the seven states with no lights' work of its own, entered in the dark with the lights off, leaves them
    /// off: no on, and no scene read but the one of the Verification a state was reached through.
    /// </summary>
    [TestCase(Boot, 0)]
    [TestCase(Detection, 0)]
    [TestCase(Tracking, 1)]
    [TestCase(Interaction, 1)]
    [TestCase(Alert, 0)]
    [TestCase(Recovery, 0)]
    [TestCase(Fault, 0)]
    public async Task AStateWithNoLightsWork_EnteredInTheDark_LeavesTheLightsOff(
        OperatingState state, int verificationReads)
    {
        await UntilAsync(() => Offs() == 1, "Watching's off");

        await EnterInTheDarkAsync(state);

        // The lights' work runs one task after another, so Watching's off comes only once the state's own has ended.
        await WatchAgainFromAsync(state);
        await UntilAsync(() => Offs() == 2, "Watching's off again");

        Assert.Multiple(() =>
        {
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(_rig.TurnLogger.Lines, Does.Not.Contain(OnLine));
            Assert.That(_camera.SceneReads, Is.EqualTo(verificationReads));
        });
    }

    /// <summary>A read-back of the output that fails changes nothing, reads no scene, and says so once.</summary>
    [Test]
    public async Task AFailedReadBack_ChangesNothing()
    {
        var visit = await _rig.WakeAsync();
        Hardware.Fail(LightsCall.ReadOutput);

        await _rig.AcceptAsync(visit);
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines,
                Is.EqualTo(new[] { Line(ControllerMessage.LightsOutputUnreadable) }));
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(_camera.SceneReads, Is.Zero);
        });
    }

    /// <summary>
    /// A run of Watching entries with the lights already off writes no information line after the first.
    /// </summary>
    [Test]
    public async Task ARunOfWatchingEntries_WithTheLightsOff_WritesNoInformationLine()
    {
        _camera.Scene = SceneLight.Light;

        await _rig.WatchAgainAsync(await _rig.VerifyAsync());
        await _rig.WatchAgainAsync(await _rig.VerifyAsync());
        await UntilAsync(() => _rig.TurnLogger.Lines.Count == 3, "The third off");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.TurnLogger.Lines.Skip(1).Select(line => line.Level), Is.All.EqualTo(LogLevel.Debug));
            Assert.That(_rig.LightsLogger.Lines,
                Is.EqualTo(new[]
                {
                    Line(ControllerMessage.SceneLightEnough), Line(ControllerMessage.SceneLightEnough)
                }));
        });
    }

    /// <summary>
    /// The controller moves on while Watching's off is still held in its switch, never waiting for it.
    /// </summary>
    [Test]
    public async Task TheController_NeverWaitsForItsLights()
    {
        var visit = await _rig.VerifyAsync();
        await UntilAsync(() => Hardware.IsLit, "The lights on");
        var held = Hardware.Hold(LightsCall.Switch);
        await _rig.WatchAgainAsync(visit);
        await held.Reached.WaitAsync(Patience);

        await _rig.WakeAsync();
        var stillHeld = Hardware.IsLit;
        held.Release();

        Assert.That(stillHeld, Is.True, "the controller waited for its off before it moved on");
    }

    /// <summary>
    /// A Verification whose state changed before its read-back, the old lease not yet cancelled, ends as the state's
    /// end: one line saying so, and no warning.
    /// </summary>
    [Test]
    public async Task AChangeBeforeTheReadBack_EndsTheVerification_WithNoWarning()
    {
        using var lease = new CancellationTokenSource();
        var ticket = new StateTicket(_rig.States.Ticket.Generation, Verification, NineAtNight, lease.Token);
        var logger = new RecordingLogger<ControllerLights>();

        await _rig.WakeAsync();
        await LightsOutsideTheController(logger).Enter(Verification, ticket, CancellationToken.None)
            .WaitAsync(Patience);

        Assert.That(logger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.VerificationEndedBeforeScene) }));
    }

    /// <summary>
    /// A Verification whose state changed while its read-back was held, the old lease not yet cancelled, has its scene
    /// read refused and ends as the state's end: one line saying so, and no warning.
    /// </summary>
    [Test]
    public async Task AChangeDuringTheReadBack_EndsTheVerification_WithNoWarning()
    {
        await UntilAsync(() => _rig.TurnLogger.Lines.Contains(OffLine), "Watching's off");
        using var lease = new CancellationTokenSource();
        var ticket = new StateTicket(_rig.States.Ticket.Generation, Verification, NineAtNight, lease.Token);
        var logger = new RecordingLogger<ControllerLights>();
        var held = Hardware.Hold(LightsCall.ReadOutput);
        var deciding = LightsOutsideTheController(logger).Enter(Verification, ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        await _rig.WakeAsync();
        held.Release();
        await deciding.WaitAsync(Patience);

        Assert.That(logger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.VerificationEndedBeforeScene) }));
    }

    /// <summary>
    /// The controller's lights a second time, over the rig's own turn, camera and register, entered by the test alone,
    /// so it can hand them a ticket of its own.
    /// </summary>
    private ControllerLights LightsOutsideTheController(RecordingLogger<ControllerLights> logger)
    {
        var calls = new PartCalls(_rig.Register, _rig.Overdue);
        var scenes = new SceneReads(_rig.Camera, _rig.Work, calls, new RecordingLogger<SceneReads>());
        return new ControllerLights(_rig.Turn!, scenes, _rig.Register, logger);
    }

    /// <summary>Takes the watching camera into this state, the scene dark and the lights off as it enters.</summary>
    private Task EnterInTheDarkAsync(OperatingState state) =>
        state switch
        {
            Boot => FaultThenBootAsync(),
            Detection => _rig.WakeAsync(),
            Tracking => TrackAsync(),
            Interaction => InteractAsync(),
            Alert => ControlTheAlertAsync(AlertControlKind.Request, Alert),
            Recovery => RecoverFromDetectionAsync(),
            Fault => LoseTheSpeakerAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };

    /// <summary>
    /// Takes the camera from this state back to Watching, the way that state is left; Boot's own check has already
    /// brought it.
    /// </summary>
    private Task WatchAgainFromAsync(OperatingState state) =>
        state switch
        {
            Boot => Task.CompletedTask,
            Detection => RecoverThenWatchAsync(StateInput.PresenceGone(drivingEventAccepted: false)),
            Tracking => RecoverThenWatchAsync(StateInput.PresenceGone(drivingEventAccepted: true)),
            Interaction => RecoverThenWatchAsync(StateInput.TargetLeft()),
            Alert => ClearTheAlertThenWatchAsync(),
            Recovery => EndTheClearPeriodAsync(),
            Fault => BootAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };

    /// <summary>The controller hears this, which brings Recovery, and then Recovery's clear period ends.</summary>
    private async Task RecoverThenWatchAsync(StateInput leaving)
    {
        Write(leaving);
        await _rig.UntilAsync(Recovery);
        await EndTheClearPeriodAsync();
    }

    /// <summary>The brain clears the test's alert, which brings Recovery, and then its clear period ends.</summary>
    private async Task ClearTheAlertThenWatchAsync()
    {
        await ControlTheAlertAsync(AlertControlKind.Clear, Recovery);
        await EndTheClearPeriodAsync();
    }

    /// <summary>
    /// Recovery's clear period ends as its timer would say, without the clock moving, and the camera watches again.
    /// </summary>
    private async Task EndTheClearPeriodAsync()
    {
        Write(StateInput.ClearPeriodEnded());
        await _rig.UntilAsync(Watching);
    }

    /// <summary>
    /// Verifies on a light scene, so Verification reads it once and leaves the lights off, then darkens the scene and
    /// confirms the event, so the camera tracks.
    /// </summary>
    private async Task TrackAsync()
    {
        _camera.Scene = SceneLight.Light;
        var visit = await _rig.VerifyAsync();
        await UntilAsync(() => Decisions() == 1, "Verification's decision");

        _camera.Scene = SceneLight.Dark;
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Confirmed));
        await _rig.UntilAsync(Tracking);
    }

    /// <summary>Tracks in the dark, then the target comes into range.</summary>
    private async Task InteractAsync()
    {
        await TrackAsync();
        Write(StateInput.TargetInZone());
        await _rig.UntilAsync(Interaction);
    }

    /// <summary>The camera wakes, and its target goes before the board accepts the event.</summary>
    private async Task RecoverFromDetectionAsync()
    {
        await _rig.WakeAsync();
        Write(StateInput.PresenceGone(drivingEventAccepted: false));
        await _rig.UntilAsync(Recovery);
    }

    /// <summary>The brain asks for, or clears, the test's one alert, and the camera reaches this state.</summary>
    private async Task ControlTheAlertAsync(AlertControlKind kind, OperatingState reached)
    {
        _rig.Flow.Send(new FlowInput.AlertControl(_alertRequest, kind));
        await _rig.UntilAsync(reached);
    }

    /// <summary>A required part is lost, and the camera falls to Fault.</summary>
    private async Task LoseTheSpeakerAsync()
    {
        _rig.Register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        await _rig.UntilAsync(Fault);
    }

    /// <summary>Every part answers again, so Fault ends in Boot, whose check brings Watching.</summary>
    private async Task BootAsync()
    {
        await _rig.Register.RefreshAsync(CancellationToken.None);
        await _rig.UntilAsync(Watching);
    }

    /// <summary>Falls to Fault and comes back through Boot to Watching.</summary>
    private async Task FaultThenBootAsync()
    {
        await LoseTheSpeakerAsync();
        await BootAsync();
    }

    /// <summary>Tells the controller this, stamped with the state now, as its own work would.</summary>
    private void Write(StateInput input) => _rig.Queue.Write(new ControlInput.Made(input, _rig.States.Ticket));

    /// <summary>How many offs the turn has written, the first at information and any after it at debug.</summary>
    private int Offs() => _rig.TurnLogger.Lines.Count(line => line.Text == OffLine.Text);

    /// <summary>How many Verification entries have decided so far: each switches on or says why it didn't.</summary>
    private int Decisions() =>
        _rig.LightsLogger.Lines.Count + _rig.TurnLogger.Lines.Count(line => line == OnLine);

    /// <summary>The pretend hardware behind the rig's lights.</summary>
    private PretendLightsHardware Hardware => _rig.Lights!.Hardware;

    /// <summary>The line the turn writes for the controller's off.</summary>
    private static (LogLevel Level, string Text) OffLine =>
        LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off, LightsRequester.Controller);

    /// <summary>The line the turn writes for the controller's on.</summary>
    private static (LogLevel Level, string Text) OnLine =>
        LightsRig.SwitchLine(LogLevel.Information, LightsOutput.On, LightsRequester.Controller);

    /// <summary>The controller's information line, with no holes, saying why its lights stayed as they were.</summary>
    internal static (LogLevel, string) Line(ControllerMessage why) => (LogLevel.Information, MessageText.Template(why));

    /// <summary>How long a test waits, in real time, for a held call to be reached.</summary>
    private static TimeSpan Patience => TimeSpan.FromSeconds(10);
}
