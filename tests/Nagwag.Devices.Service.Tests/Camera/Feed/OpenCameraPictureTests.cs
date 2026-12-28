using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// A picture over MCP from a camera that rests or is kept open: it goes out as any other does, and a camera that is
/// busy says so to its caller and to nobody else.
/// </summary>
public class OpenCameraPictureTests
{
    /// <summary>What a caller hears of a busy camera.</summary>
    private const string Busy =
        "The camera is busy with another picture, or is just starting or closing. No picture was taken.\n" +
        "Ask once more in a few seconds; if it is still busy, stop asking and say so.";

    /// <summary>Longer than the camera rests after a failure before a trial may come.</summary>
    private static readonly TimeSpan PastTheRest = TimeSpan.FromSeconds(31);

    /// <summary>
    /// While the open camera closes, a picture is answered as busy without waiting for it, and once its program is
    /// gone the next picture is a single still.
    /// </summary>
    [Test]
    public async Task AClosingCamera_AnswersBusy_AndGivesASingleStillOnceItIsGone()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        rig.Port.HoldEnds();
        var closing = rig.Hardware.CloseAsync();

        var busy = await rig.CaptureAsync();
        rig.Port.LetEndsGo();
        await closing.WaitAsync(OpenCameraRig.Patience);
        var next = await rig.CaptureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(busy.IsError, Is.True);
            Assert.That(TextOf(busy).ReplaceLineEndings("\n"), Is.EqualTo(Busy));
            Assert.That(next.IsError, Is.Not.True);
            Assert.That(next.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
            Assert.That(rig.Stills.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A busy answer is no failure: the module stays ok, no trial is owed once the camera has rested, nothing is
    /// warned of, and the next picture is taken.
    /// </summary>
    [Test]
    public async Task ABusyAnswer_MarksNothingDown_AndTheNextPictureIsTaken()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        rig.Port.HoldEnds();
        var closing = rig.Hardware.CloseAsync();
        int linesBefore = (await rig.ReadLogAsync()).Count;

        await rig.CaptureAsync();
        var afterTheAnswer = rig.Module;
        rig.Port.LetEndsGo();
        await closing.WaitAsync(OpenCameraRig.Patience);
        rig.Clock.Advance(PastTheRest);
        bool trialOwed = rig.Driver.IsTrialDue;
        await rig.Register.RefreshAsync(CancellationToken.None);
        var afterACheck = rig.Module;

        // Read before the next picture, whose pretend single still has no sensor time, which the driver warns of.
        LogEntry[] warnings =
            [.. (await rig.ReadLogAsync()).Skip(linesBefore).Where(line => line.Level >= LogLevel.Warning)];
        var next = await rig.CaptureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(afterTheAnswer, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(trialOwed, Is.False);
            Assert.That(afterACheck, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(warnings.Select(line => line.Text), Is.Empty);
            Assert.That(next.IsError, Is.Not.True);
            Assert.That(next.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// An open camera's picture is the first one taken a whole exposure after the call, answered as a link and a line,
    /// with no single still asked for.
    /// </summary>
    [Test]
    public async Task AnOpenCamera_GivesTheFirstPictureTakenLateEnough_AndTakesNoStill()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        // The next picture is due 50 ms after the call, too soon to count, and the one after it 550 ms after.
        rig.Clock.Advance(TimeSpan.FromMilliseconds(450));
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);

        rig.Clock.Advance(TimeSpan.FromMilliseconds(50));
        await rig.DealtWithAsync(2);
        rig.Clock.Advance(OpenCameraRig.Pace);
        var picture = await capture;
        var bytes = await rig.ReadAsync(picture);

        Assert.Multiple(() =>
        {
            Assert.That(picture.IsError, Is.Not.True);
            Assert.That(picture.Content.OfType<ResourceLinkBlock>().Single().Uri,
                Does.StartWith("nagwag://camera/gate-camera/frames/"));
            Assert.That(TextOf(picture),
                Does.StartWith("Taken at 2026-12-27T21:00:02Z, facing pan 0 and tilt 0 degrees."));
            Assert.That(bytes[^1], Is.EqualTo((byte)3), "not the third picture of the open camera");
            Assert.That(rig.Stills.StillsStarted, Is.Zero);
        });
    }

    /// <summary>
    /// In Watching the open camera runs on and always has a picture nearly ready. A call is refused all the same, and
    /// the camera never hears of it.
    /// </summary>
    [Test]
    public async Task ACallInWatching_IsRefused_AndTheOpenCameraIsNotAsked()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        rig.GoToWatching();
        rig.Clock.Advance(OpenCameraRig.Pace);
        await rig.DealtWithAsync(2);
        int waited = rig.CallersWaited;

        var refused = await rig.CaptureAsync();

        var inWatching = new StateRefusedHoles(DeviceTool.CameraCaptureFrame.Wire(), OperatingState.Watching);
        Assert.Multiple(() =>
        {
            Assert.That(refused.IsError, Is.True);
            Assert.That(TextOf(refused), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, inWatching)));
            Assert.That(rig.CallersWaited, Is.EqualTo(waited), "the open camera was asked");
            Assert.That(rig.Stills.StillsStarted, Is.Zero);
            Assert.That(rig.Frames.Count, Is.Zero);
        });
    }

    /// <summary>
    /// A call let in while somebody was there still waits when the camera goes back to Watching, and only then does its
    /// picture come. It is told to ask again, with no link, and the picture is kept nowhere.
    /// </summary>
    [Test]
    public async Task APictureThatComesOnceTheStateIsWatching_IsAskedAgain_AndNothingIsKept()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);

        rig.GoToWatching();
        rig.Clock.Advance(OpenCameraRig.Pace);
        var answer = await capture;

        Assert.Multiple(() =>
        {
            Assert.That(answer.IsError, Is.True);
            Assert.That(TextOf(answer), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(answer.Content.OfType<ResourceLinkBlock>(), Is.Empty);
            Assert.That(rig.Frames.Count, Is.Zero);
        });
    }

    /// <summary>
    /// The camera ran on through Watching and then the Eye notices somebody. The first picture a call gets was taken
    /// after that call, though newer ones than any it gave before lay behind it.
    /// </summary>
    [Test]
    public async Task OnceTheEyeNotices_TheFirstPictureGiven_WasTakenAfterThatCall()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        await rig.OpenAsync();
        rig.GoToWatching();
        rig.Clock.Advance(OpenCameraRig.Pace);
        await rig.DealtWithAsync(2);
        rig.Clock.Advance(OpenCameraRig.Pace);
        await rig.DealtWithAsync(3);

        // The fourth picture is due 50 ms after the call, too soon to count, and the fifth is the first that does.
        rig.Clock.Advance(TimeSpan.FromMilliseconds(450));
        rig.Notice();
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);
        rig.Clock.Advance(TimeSpan.FromMilliseconds(50));
        await rig.DealtWithAsync(4);
        bool cameTooSoon = capture.IsCompleted;
        rig.Clock.Advance(OpenCameraRig.Pace);
        var picture = await capture;
        var bytes = await rig.ReadAsync(picture);

        Assert.That(cameTooSoon, Is.False);
        Assert.That(bytes[^1], Is.EqualTo((byte)5), "not the fifth picture of the open camera");
    }

    /// <summary>A camera at rest takes one single still and opens nothing.</summary>
    [Test]
    public async Task ACameraAtRest_TakesOneSingleStill_AndOpensNothing()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        int openedByTheProof = rig.Port.Openings;

        var picture = await rig.CaptureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(picture.IsError, Is.Not.True);
            Assert.That(picture.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
            Assert.That(rig.Stills.StillsStarted, Is.EqualTo(1));
            Assert.That(rig.Port.Openings, Is.EqualTo(openedByTheProof));
        });
    }

    /// <summary>
    /// An open camera lost while a caller waits is the gate's fixed failure with the module down for its reason, and
    /// the gate refuses the next call for that part.
    /// </summary>
    [Test]
    public async Task AnOpenCameraLostUnderACaller_IsTheFixedFailure_AndTheNextIsRefusedForThePart()
    {
        await using var rig = await OpenCameraRig.AtRestAsync();
        var feed = await rig.OpenAsync();
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);

        feed.Die();
        var failed = await capture;
        var module = rig.Module;
        var next = await rig.CaptureAsync();

        var down = new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault);
        var notOk = new PartsNotOkHoles(DeviceTool.CameraCaptureFrame.Wire(), ToolGate.PartsInWords([down]));
        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(TextOf(failed), Is.EqualTo(FixedFailure.TextFor(DeviceTool.CameraCaptureFrame)));
            Assert.That(module, Is.EqualTo(down));
            Assert.That(TextOf(next), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, notOk)));
        });
    }

    /// <summary>While an open camera gives a picture, a turn is refused as busy and the head stays put.</summary>
    [Test]
    public async Task ATurnWhileAnOpenCameraGivesAPicture_IsRefused_AndTheHeadStaysPut()
    {
        await using var rig = await OpenCameraRig.UngatedAsync();
        await rig.OpenAsync();
        int waited = rig.CallersWaited;
        var capture = rig.CaptureAsync();
        await rig.AnotherCallerWaitsAsync(waited);

        var pan = await rig.PanAsync(20);
        rig.Clock.Advance(OpenCameraRig.Pace);
        var picture = await capture;

        Assert.Multiple(() =>
        {
            Assert.That(pan.IsError, Is.True);
            Assert.That(TextOf(pan), Is.EqualTo("The camera is taking a picture. Ask again once it has taken it."));
            Assert.That(TextOf(picture), Does.Contain("facing pan 0 and tilt 0 degrees."));
            Assert.That(rig.Driver.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
