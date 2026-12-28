using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Tools.Adjusting;

/// <summary>
/// A picture with settings of its own asked for through the real gate, over the real camera's driver and the pretend
/// hardware: what its caller hears when it can't come, and that no other work is any the worse for it.
/// </summary>
internal sealed class AdjustedAtTheGateTests
{
    private const string Automatic = """{"focus":{"mode":"automatic","range":"full"}}""";

    /// <summary>A picture that looks for focus, as <see cref="Automatic"/> asks for it.</summary>
    private static readonly PictureRequest Focused =
        new() { Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) };

    /// <summary>With the camera down both picture tools are refused alike, naming it.</summary>
    [Test]
    public async Task WithTheCameraDown_BothToolsAreRefused_NamingIt(
        [Values(CameraCaptureFrame, CameraCaptureAdjusted)] DeviceTool tool)
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Alert);
        var before = rig.Hardware.StillsStarted;

        var answer = await rig.CallAtTheGateAsync(tool);

        var notOk = new PartsNotOkHoles(tool.Wire(), ToolGate.PartsInWords([rig.Module]));
        AssertRefused(answer, MessageText.Format(GateToolMessage.PartsNotOk, notOk), code: null);
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before), "the camera was asked");
    }

    /// <summary>
    /// Settings hold for their own picture alone: the ordinary one after it hears only the usual ones, and the look at
    /// the light, which this camera answers without a picture, asks for none.
    /// </summary>
    [Test]
    public async Task ItsSettings_AreGoneWithIt()
    {
        using var rig = await WorkingAsync();
        var before = rig.Hardware.Requests.Count;

        await rig.CallAtTheGateAsync(CameraCaptureAdjusted, Automatic);
        await rig.CallAtTheGateAsync(CameraCaptureFrame);
        var light = await rig.LookAtTheLightAsync();

        Assert.That(rig.Hardware.Requests.Skip(before), Is.EqualTo(new[] { Focused, PictureRequest.Usual }));
        Assert.That(light, Is.EqualTo(SceneLight.Unknown));
    }

    /// <summary>
    /// A call that can't be read is answered in the reader's own words while another one's picture runs. It calls
    /// nothing off and never asks the camera.
    /// </summary>
    [Test]
    public async Task ARefusedCall_CallsNothingOff_AndNeverAsksTheCamera()
    {
        using var rig = await WorkingAsync();
        var held = rig.Hardware.Hold();
        var running = rig.CallAtTheGateAsync(CameraCaptureAdjusted, Automatic);
        await held.Reached.WaitAsync(TrialRig.Patience);
        var before = rig.Hardware.StillsStarted;

        var refused = await rig.CallAtTheGateAsync(CameraCaptureAdjusted, """{"zoom":2}""");
        held.Release();
        var taken = await running.WaitAsync(TrialRig.Patience);

        AssertRefused(refused, "This tool has no value named \"zoom\". No picture was taken.", code: null);
        Assert.That(taken.IsError, Is.Not.True, TrialRig.WordsOf(taken));
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before), "the camera was asked");
    }

    /// <summary>
    /// A picture that gave way says so, as an error a program can tell. No part is down, nothing is logged as failed
    /// and only the ordinary picture is kept.
    /// </summary>
    [Test]
    public async Task APictureThatGaveWay_SaysSo_AndIsNoFailure()
    {
        using var rig = await WorkingAsync();
        var held = rig.Hardware.Hold();
        var borrowing = rig.CallAtTheGateAsync(CameraCaptureAdjusted, Automatic);
        await held.Reached.WaitAsync(TrialRig.Patience);

        var ordinary = await rig.CallAtTheGateAsync(CameraCaptureFrame);
        var gaveWay = await borrowing.WaitAsync(TrialRig.Patience);

        AssertRefused(gaveWay,
            "The camera was needed for other work that comes first, so this picture was called off and none was " +
            "kept.\nNothing is broken.\nAsk once more in a few seconds; if the camera is still needed, stop asking " +
            "and say so.", ToolRefusal.CameraBusy);
        Assert.That(ordinary.IsError, Is.Not.True, TrialRig.WordsOf(ordinary));
        Assert.That(rig.Frames.Count, Is.EqualTo(1));
        Assert.That(rig.Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(rig.GateLog.Lines, Is.Empty);
    }

    /// <summary>
    /// A camera at work, and one its heat has slowed, are answered as for an ordinary picture: busy with no seconds,
    /// or too soon with the seconds left.
    /// </summary>
    [Test]
    public async Task ABusyCamera_AndASlowedOne_AreToldApartByTheirCode()
    {
        using var rig = await WorkingAsync();
        rig.Pace = new CallersPace(new ShownWarmth(WarmthStage.Slowed), rig.Clock);
        var held = rig.Hardware.Hold();
        var running = rig.CallAtTheGateAsync(CameraCaptureFrame);
        await held.Reached.WaitAsync(TrialRig.Patience);

        var busy = await rig.CallAtTheGateAsync(CameraCaptureAdjusted);
        held.Release();
        await running.WaitAsync(TrialRig.Patience);
        var slowed = await rig.CallAtTheGateAsync(CameraCaptureAdjusted);

        AssertRefused(busy, "The camera is taking a picture. Ask again once it has taken it.", ToolRefusal.CameraBusy);
        Assert.That((slowed.IsError, RefusalNote.FindIn(slowed.Meta), RefusalNote.FindSecondsIn(slowed.Meta)),
            Is.EqualTo(((bool?)true, (ToolRefusal?)ToolRefusal.TooSoon, (int?)60)));
    }

    /// <summary>
    /// A camera that fails during the picture is a fault as for any other: the gate's one fixed failure, with no code,
    /// and its part down.
    /// </summary>
    [Test]
    public async Task ACameraThatFailsMeanwhile_IsAFaultAsForAnyOther()
    {
        using var rig = await WorkingAsync();
        rig.Hardware.Fail(CameraCause.ExitFailed);

        var failed = await rig.CallAtTheGateAsync(CameraCaptureAdjusted, Automatic);

        AssertRefused(failed, FixedFailure.TextFor(CameraCaptureAdjusted), code: null);
        Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)));
    }

    /// <summary>
    /// During an alert it is kept, stamped, linked and read just like an ordinary one, on the whole service.
    /// </summary>
    [Test]
    public async Task DuringAnAlert_ItIsKeptAndReadLikeAnyOther()
    {
        await using var scenario = new CameraScenario(new PretendCamera());
        await scenario.StartInAlertAsync();

        var answer = await scenario.Client.CallToolAsync(CameraCaptureAdjusted.Wire()).AsTask()
            .WaitAsync(CameraScenario.Patience);

        var link = answer.Content.OfType<ResourceLinkBlock>().Single();
        var read = await scenario.Client.ReadResourceAsync(link.Uri);
        scenario.FrameAddress.TryRead(link.Uri, out var id);
        Assert.That(scenario.Frames.TryFindStamp(id, out var stamp), Is.True);
        Assert.That((stamp!.State, stamp.Generation, stamp.IsAdjusted),
            Is.EqualTo((OperatingState.Alert, scenario.States.Ticket.Generation, true)));
        Assert.That(((BlobResourceContents)read.Contents.Single()).DecodedData.Length, Is.EqualTo(link.Size));
        Assert.That(FrameReply.FindIn(link.Meta)?.IsAdjusted, Is.True);
    }

    /// <summary>The call was refused in exactly these words, with this code or none, and no picture.</summary>
    private static void AssertRefused(CallToolResult answer, string words, ToolRefusal? code)
    {
        Assert.That(answer.IsError, Is.True);
        Assert.That(TrialRig.WordsOf(answer), Is.EqualTo(words));
        Assert.That(RefusalNote.FindIn(answer.Meta), Is.EqualTo(code));
        Assert.That(answer.Content.OfType<ResourceLinkBlock>(), Is.Empty);
    }

    /// <summary>A camera that works, in an alert, where the gate lets pictures in.</summary>
    private static async Task<TrialRig> WorkingAsync()
    {
        var rig = await TrialRig.WorkingAsync();
        rig.Enter(OperatingState.Alert);
        return rig;
    }
}
