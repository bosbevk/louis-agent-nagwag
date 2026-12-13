using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;
using static Nagwag.Devices.Service.Tests.Control.Lights.ControllerLightsTests;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// A caller's switch beside the controller's own: one in the controller's Verification holds its on back, wherever
/// it began, a caller's on is still darkened by Watching's off, and a Watching left before its entry runs switches
/// nothing.
/// </summary>
public sealed class CallerSwitchTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private ControllerRig _rig = null!;
    private HeldSceneCamera _camera = null!;

    /// <summary>A controller fitted with ok lights, on a camera whose scene read is held, watching.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _camera = new HeldSceneCamera();
        _rig = await WithLightsAsync(_camera);
        await _rig.StartWatchingAsync();
    }

    /// <summary>The controller stops and the lights go with it.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// A caller's off let in during Watching that runs in Verification while the scene is read stops the
    /// controller's on: the dark answer leaves the lights dark, and the controller says why once.
    /// </summary>
    [Test]
    public async Task ACallersOffWhileTheSceneIsRead_HoldsTheControllersOnBack()
    {
        var letIn = _rig.States.Ticket;
        await _rig.VerifyAsync();
        await _camera.Reached.WaitAsync(Patience);

        await _rig.Turn!.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, letIn, CancellationToken.None);
        _camera.Answer(SceneLight.Dark);
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.CallerSwitchedLights) }));
            Assert.That(Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A caller's off still switching as the camera moves into Verification, finishing after, holds the controller
    /// back before it even reads the output, so the lights stay dark and no scene is read.
    /// </summary>
    [Test]
    public async Task ACallersOffFinishingAfterTheChange_HoldsTheControllerBack()
    {
        var visit = await _rig.WakeAsync();
        var held = Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn!.SwitchAsync(
            LightsRequester.Caller, LightsOutput.Off, _rig.States.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        await _rig.AcceptAsync(visit);
        held.Release();
        await off.WaitAsync(Patience);
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.CallerSwitchedLights) }));
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(_camera.Reads, Is.Zero);
        });
    }

    /// <summary>
    /// A caller's on in Verification whose switch lands after the move to Watching is still darkened by Watching's
    /// off, which waits for it.
    /// </summary>
    [Test]
    public async Task ACallersOnLandingInWatching_IsStillDarkened()
    {
        var visit = await _rig.VerifyAsync();
        await _camera.Reached.WaitAsync(Patience);
        var held = Hardware.Hold(LightsCall.Switch);
        var on = _rig.Turn!.SwitchAsync(
            LightsRequester.Caller, LightsOutput.On, _rig.States.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(Patience);

        await _rig.WatchAgainAsync(visit);
        held.Release();
        await on.WaitAsync(Patience);
        await UntilAsync(() => _rig.TurnLogger.Lines.Count(line => line == OffLine()) == 2, "Watching's off");

        Assert.Multiple(() =>
        {
            Assert.That(Hardware.IsLit, Is.False);
            Assert.That(_rig.TurnLogger.Lines[^2],
                Is.EqualTo(LightsRig.SwitchLine(LogLevel.Information, LightsOutput.On)));
        });
    }

    /// <summary>
    /// A Watching the ledger leaves before its entry runs, offering an event that waited, never switches the lights
    /// off: lit before it, they are still lit in the Verification after.
    /// </summary>
    [Test]
    public async Task AWatchingLeftBeforeItsEntry_SwitchesNothing()
    {
        var visit = await _rig.WakeAsync();
        _rig.Queue.Write(
            new ControlInput.Made(StateInput.PresenceGone(drivingEventAccepted: false), _rig.States.Ticket));
        await _rig.UntilAsync(Recovery);
        // The board's word reaches the queue through the flow's own reader, so the clear period's end is written only
        // once the ledger holds it, or Watching would be entered with no event waiting.
        _rig.Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Accepted));
        await UntilAsync(() => _rig.Ledger.Find(visit)?.Has(OutcomeKind.Accepted) == true, "The board's acceptance");
        await _rig.Lights!.Driver.TurnOnAsync(CancellationToken.None);
        var linesBefore = _rig.TurnLogger.Lines.Count;

        _rig.Queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), _rig.States.Ticket));
        await _rig.UntilAsync(Verification);
        await UntilAsync(() => _rig.LightsLogger.Lines.Count > 0, "The controller's line");

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsLogger.Lines, Is.EqualTo(new[] { Line(ControllerMessage.LightsAlreadyLit) }));
            Assert.That(Hardware.IsLit, Is.True);
            Assert.That(_rig.TurnLogger.Lines.Count, Is.EqualTo(linesBefore));
        });
    }

    /// <summary>The pretend hardware behind the rig's lights.</summary>
    private PretendLightsHardware Hardware => _rig.Lights!.Hardware;

    /// <summary>The line the turn writes for the controller's off.</summary>
    private static (LogLevel, string) OffLine() =>
        LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off, LightsRequester.Controller);
}
