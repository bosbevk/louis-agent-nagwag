using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Lights;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Lights;

/// <summary>
/// The controller asks the register what the gate asks for a caller's on before it takes the lights' turn: lights not
/// ok read no scene and leave the camera free, the driver still refuses a latch the register hasn't seen, a
/// recommissioning lets the next Verification switch on, and Watching's off runs whatever the lights' health. A camera
/// with no lights starts no lights' work at all.
/// </summary>
public sealed class LightsHealthTests
{
    private PretendCamera _camera = null!;
    private ControllerRig? _rig;

    /// <summary>A fresh camera that finds the scene dark, with no rig yet.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera { Scene = SceneLight.Dark };
        _rig = null;
    }

    /// <summary>The controller stops and the lights go with it.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_rig is not null)
            await _rig.DisposeAsync();
    }

    /// <summary>
    /// On a dark scene, latched lights the register knows of read no scene and say why once, while ok lights read it
    /// once and switch on.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task OnADarkScene_OnlyOkLightsReadTheScene(bool latched)
    {
        var rig = await StartAsync();
        if (latched)
            await LatchAsync(rig);

        await rig.VerifyAsync();
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0 || rig.Lights!.Hardware.IsLit, "The decision");

        Assert.Multiple(() =>
        {
            Assert.That(_camera.SceneReads, Is.EqualTo(latched ? 0 : 1));
            Assert.That(rig.Lights!.Hardware.IsLit, Is.EqualTo(!latched));
            Assert.That(rig.LightsLogger.Lines, Is.EqualTo(latched ? new[] { NotOkLine() } : []));
        });
    }

    /// <summary>
    /// While the lights are down, a caller's capture finds the camera free, never busy with a scene read.
    /// </summary>
    [Test]
    public async Task WhileTheLightsAreDown_ACallersCaptureIsntRefusedBusy()
    {
        var rig = await StartAsync();
        await LatchAsync(rig);

        await rig.VerifyAsync();
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The controller's line");
        var taken = rig.Work.TryTake(CameraJob.Capture, rig.States.Ticket, CancellationToken.None, out var joined,
            out var refusal);
        joined?.Dispose();

        Assert.That(taken, Is.True, refusal?.Words);
    }

    /// <summary>
    /// A latch after the register's last refresh is refused by the driver itself, which marks the lights down, and the
    /// controller says so once at information, never as a warning.
    /// </summary>
    [Test]
    public async Task ALatchTheRegisterHasntSeen_IsRefusedByTheDriver_AndSaidOnce()
    {
        var rig = await StartAsync();
        rig.Lights!.Driver.AssertInhibit();

        await rig.VerifyAsync();
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The controller's line");

        var refused = new LightsOnRefusedHoles(PartReason.ProtectionLockout.Wire());
        var line = (LogLevel.Information, MessageText.Format(ControllerMessage.LightsOnRefused, refused));
        Assert.Multiple(() =>
        {
            Assert.That(rig.LightsLogger.Lines, Is.EqualTo(new[] { line }));
            Assert.That(rig.Lights.Hardware.IsLit, Is.False);
            Assert.That(_camera.SceneReads, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Lights locked out at the start, once recommissioned and refreshed, are switched on by the next Verification.
    /// </summary>
    [Test]
    public async Task ARecommissioningAndARefresh_LetTheNextVerificationSwitchOn()
    {
        var rig = await StartAsync(lockedOut: true);
        var first = await rig.VerifyAsync();
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The first Verification's line");
        await rig.WatchAgainAsync(first);

        await rig.Lights!.RecommissionAsync();
        await rig.Register.RefreshAsync(CancellationToken.None);
        await rig.VerifyAsync();

        await UntilAsync(() => rig.Lights.Hardware.IsLit, "The lights on");
        Assert.That(rig.LightsLogger.Lines, Is.EqualTo(new[] { NotOkLine() }));
    }

    /// <summary>Watching's off runs while the register holds the lights down.</summary>
    [Test]
    public async Task WatchingsOff_RunsWhileTheLightsAreDown()
    {
        var rig = await StartAsync(lockedOut: true);
        var visit = await rig.VerifyAsync();
        await UntilAsync(() => rig.LightsLogger.Lines.Count > 0, "The controller's line");
        var before = OffsOf(rig);

        await rig.WatchAgainAsync(visit);

        await UntilAsync(() => OffsOf(rig) == before + 1, "Watching's off");
    }

    /// <summary>A camera with no lights enters Watching and Verification reading no scene.</summary>
    [Test]
    public async Task WithNoLights_NoSceneIsRead()
    {
        _rig = new ControllerRig(_camera);
        await _rig.StartWatchingAsync();

        await _rig.WatchAgainAsync(await _rig.VerifyAsync());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(1));

        Assert.That(_camera.SceneReads, Is.Zero);
    }

    /// <summary>A controller fitted with lights, ok or locked out, on the dark camera, watching.</summary>
    private async Task<ControllerRig> StartAsync(bool lockedOut = false)
    {
        _rig = await WithLightsAsync(_camera, lockedOut);
        await _rig.StartWatchingAsync();
        return _rig;
    }

    /// <summary>Latches the lights by their inhibit, and lets the register see it.</summary>
    private static async Task LatchAsync(ControllerRig rig)
    {
        rig.Lights!.Driver.AssertInhibit();
        await rig.Register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>How many offs the turn has written for the controller, at any level.</summary>
    private static int OffsOf(ControllerRig rig) =>
        rig.TurnLogger.Lines.Count(line =>
            line.Text == LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off, LightsRequester.Controller).Text);

    /// <summary>The controller's line for lights the register holds unavailable for their lockout.</summary>
    private static (LogLevel, string) NotOkLine()
    {
        var lights = new PartNotOkHoles(DevicePart.InfraredLights.Wire(), PartCondition.Unavailable.Wire(),
            PartReason.ProtectionLockout.Wire());
        var notOk = new LightsNotOkHoles(MessageText.Format(GateToolMessage.PartNotOk, lights));
        return (LogLevel.Information, MessageText.Format(ControllerMessage.LightsNotOk, notOk));
    }
}
