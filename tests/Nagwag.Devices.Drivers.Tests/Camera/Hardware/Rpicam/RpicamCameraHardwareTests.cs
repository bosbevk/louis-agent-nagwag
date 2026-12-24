using System.ComponentModel;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// The camera adapter over a child the test plays by hand, on a fake clock: a still comes back whole, every failing
/// child is named by its cause, and no capture ends while its child may still hold the camera.
/// </summary>
public sealed class RpicamCameraHardwareTests
{
    /// <summary>The still's settings, with a small working cap so an oversized still is cheap to write.</summary>
    private static readonly StillSettings Settings = new()
    {
        JpegCapBytes = RpicamLimits.Provisional.SmallestJpegCapBytes
    };

    /// <summary>How long real time is given for a capture that must not have finished yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private FakeTimeProvider _clock = null!;
    private List<FakeStillChild> _started = null!;
    private RpicamCameraHardware _camera = null!;

    /// <summary>A fresh adapter over fake children, on its own fake clock.</summary>
    [SetUp]
    public void MakeTheCamera()
    {
        _clock = new FakeTimeProvider();
        _started = [];
        _camera = new RpicamCameraHardware(Settings, RpicamLimits.Provisional, _clock,
            FakeStillChild.StartingInto(_started));
    }

    /// <summary>Lets the adapter go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// A still written after a second with no metadata comes back whole with no time, and the child is let go.
    /// </summary>
    [Test]
    public async Task AStillWrittenAfterASecond_ComesBackWhole()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(1));
        _started.Single().Exit(0, FakeStillChild.Jpeg);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(capture.Result.Jpeg, Is.EqualTo(FakeStillChild.Jpeg));
            Assert.That(capture.Result.SensorTimeUtc, Is.Null);
            Assert.That(_started.Single().IsDisposed, Is.True);
        });
    }

    /// <summary>A still followed by its metadata is judged on its JPEG alone, and carries the sensor's time.</summary>
    [Test]
    public async Task AStillWithItsMetadata_IsJudgedOnItsJpegAlone_AndCarriesTheSensorsTime()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(0, FakeStillChild.WithMetadata(FakeStillChild.WallClockLine));

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(capture.Result.Jpeg, Is.EqualTo(FakeStillChild.Jpeg));
            Assert.That(capture.Result.SensorTimeUtc, Is.EqualTo(FakeStillChild.WallClock));
        });
    }

    /// <summary>A still whose metadata is junk still comes back whole, only with no time.</summary>
    [Test]
    public async Task AStillWithJunkMetadata_StillComesBack_WithNoTime()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(0, FakeStillChild.WithMetadata("FrameWallClock=junk"));

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(capture.Result.Jpeg, Is.EqualTo(FakeStillChild.Jpeg));
            Assert.That(capture.Result.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>
    /// A whole still with a header and a thumbnail inside it comes back whole, with the sensor's time.
    /// </summary>
    [Test]
    public async Task AWholeStillWithItsHeader_ComesBackWhole_WithItsTime()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(0,
            FakeStillChild.WithMetadata(FakeStillChild.JpegWithThumbnail, FakeStillChild.WallClockLine));

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(capture.Result.Jpeg, Is.EqualTo(FakeStillChild.JpegWithThumbnail));
            Assert.That(capture.Result.SensorTimeUtc, Is.EqualTo(FakeStillChild.WallClock));
        });
    }

    /// <summary>
    /// A still cut off inside its header, right after its thumbnail or in its main picture is refused as invalid,
    /// though the utility ended well: the thumbnail's own end never passes for the picture's.
    /// </summary>
    [Test]
    public async Task AStillCutOffAfterItsThumbnail_IsRefusedAsInvalid(
        [Values(FakeStillChild.HeaderEnd - 700, FakeStillChild.HeaderEnd, FakeStillChild.HeaderEnd + 700)]
        int cutAt, [Values] bool withMetadata)
    {
        byte[] cut = FakeStillChild.JpegWithThumbnail[..cutAt];
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(0,
            withMetadata ? FakeStillChild.WithMetadata(cut, FakeStillChild.WallClockLine) : cut);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.JpegInvalid));
    }

    /// <summary>
    /// A failing exit is named as a held camera only when the utility said so, a whole still with a failing exit is
    /// still a failure, and a clean exit with no whole still is refused as invalid, whatever the code.
    /// </summary>
    [TestCase(255, "ERROR: *** failed to acquire camera /base/soc/x ***\n", true, CameraCause.HeldElsewhere)]
    [TestCase(255, "ERROR: *** no cameras available ***\n", true, CameraCause.ExitFailed)]
    [TestCase(1, "", true, CameraCause.ExitFailed)]
    [TestCase(0, "", false, CameraCause.JpegInvalid)]
    public async Task AChildThatEndsBadly_IsNamedByItsCause(int exitCode, string errors, bool wholeStill,
        CameraCause cause)
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(exitCode, wholeStill ? FakeStillChild.Jpeg : [0xFF, 0xD8, 0x00], errors);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause)).EqualTo(cause));
    }

    /// <summary>A still that starts and ends right but is under the smallest a still can be is refused.</summary>
    [Test]
    public async Task AStillUnderTheSmallestSize_IsRefusedAsInvalid()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().Exit(0, [0xFF, 0xD8, .. new byte[100], 0xFF, 0xD9]);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.JpegInvalid));
    }

    /// <summary>A child that writes past the cap is killed as soon as the extra byte comes, before it ends.</summary>
    [Test]
    public async Task AStillPastTheCap_KillsTheChild_AsSoonAsTheExtraByteComes()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().WriteOutput(new byte[Settings.JpegCapBytes + 1]);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.JpegOversized));
        Assert.That(_started.Single().Killed.IsCompleted, Is.True);
    }

    /// <summary>
    /// A child stopped at its time or its cap carries what it had said by then, so a camera that explained itself and
    /// hung is told in its own words.
    /// </summary>
    [Test]
    public async Task AChildThatIsStopped_CarriesWhatItSaidByThen([Values] bool atItsCap)
    {
        using var camera = CameraWhoseChildSays("ERROR: *** the sensor went quiet ***");
        var capture = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var child = _started.Single();

        // Out of time, only the call-off may end the reading of its errors, never the kill closing them first.
        child.KeepsErrorsOpen = !atItsCap;
        if (atItsCap) child.WriteOutput(new byte[Settings.JpegCapBytes + 1]);
        else _clock.Advance(Settings.ColdTimeout);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(atItsCap ? CameraCause.JpegOversized : CameraCause.TimedOut)
                .And.Property(nameof(CaptureFailedException.Detail))
                .EqualTo("ERROR: *** the sensor went quiet ***"));
    }

    /// <summary>
    /// A child that is gone but whose errors never end is waited for no longer than the reap bound, and its still
    /// fails for its own cause, with nothing it said.
    /// </summary>
    [Test]
    public async Task ErrorsThatNeverEnd_AreWaitedForNoLongerThanTheReapBound()
    {
        using var camera = CameraWhoseChildSays("ERROR: *** the sensor went quiet ***");
        var capture = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var child = _started.Single();
        child.KeepsErrorsOpen = true;
        child.WriteOutput(new byte[Settings.JpegCapBytes + 1]);
        await FakeStillChild.OutcomeOfAsync(child.Killed);

        _clock.Advance(RpicamLimits.Provisional.ReapBound);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.JpegOversized).And.Property(nameof(CaptureFailedException.Detail)).Null);
    }

    /// <summary>What a start may throw: the system's own refusal, and one nobody foresaw.</summary>
    private static IEnumerable<Exception> StartFailures() => [new Win32Exception(2), new NotSupportedException()];

    /// <summary>
    /// A child that can't be started fails the capture as a start failure, carrying why, whatever was thrown.
    /// </summary>
    [TestCaseSource(nameof(StartFailures))]
    public async Task AChildThatCannotStart_FailsAsStartFailed_CarryingWhy(Exception why)
    {
        using var camera = new RpicamCameraHardware(Settings, RpicamLimits.Provisional, _clock, _ => throw why);

        var outcome = await FakeStillChild.OutcomeOfAsync(
            camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.That(outcome,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.StartFailed).And.Property(nameof(Exception.InnerException)).SameAs(why));
    }

    /// <summary>
    /// A failure nobody foresaw while a still is read ends the capture only once its child is killed and reaped,
    /// named, with that failure underneath; and the next capture runs.
    /// </summary>
    [Test]
    public async Task AnUnexpectedFailureWhileReading_KillsAndReapsTheChild_BeforeTheCameraIsFreed()
    {
        var unforeseen = new NotSupportedException();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var child = _started.Single();
        await FailWithItsChildStuckAsync(capture, child, unforeseen);
        await Task.Delay(Moment);
        Assert.That(capture.IsCompleted, Is.False, "the capture ended before its child was reaped");

        child.Exit(FakeStillChild.KilledExit, []);
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.ReadFailed).And.Property(nameof(Exception.InnerException)).SameAs(unforeseen));
        Assert.That(child.IsDisposed, Is.True);

        var next = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
    }

    /// <summary>
    /// A failure nobody foresaw whose child no kill ends is unreapable, with that failure underneath, and the next
    /// capture starts no second child beside it.
    /// </summary>
    [Test]
    public async Task AnUnexpectedFailure_WhoseChildWontDie_IsUnreapable_AndStartsNoSecondChild()
    {
        var unforeseen = new NotSupportedException();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        await FailWithItsChildStuckAsync(capture, _started.Single(), unforeseen);

        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.Unreapable).And.Property(nameof(Exception.InnerException)).SameAs(unforeseen));

        await FakeStillChild.OutcomeOfAsync(_camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
        Assert.That(_started, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A still past its own time stays a failure when its caller leaves while the program is being ended, so a program
    /// that hung is never taken for a caller who gave up.
    /// </summary>
    [Test]
    public async Task AStillPastItsOwnTime_WhoseCallerLeavesDuringTheReap_IsTimedOut()
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        var child = _started.Single();
        child.ShrugsOffKill = true;
        _clock.Advance(Settings.ColdTimeout);
        await FakeStillChild.OutcomeOfAsync(child.Killed);

        await callOff.CancelAsync();
        child.Exit(FakeStillChild.KilledExit, []);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// A still stopped at its cap stays oversized when its caller leaves while the program is being ended.
    /// </summary>
    [Test]
    public async Task AStillPastTheCap_WhoseCallerLeavesDuringTheReap_IsOversized()
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        var child = _started.Single();
        child.ShrugsOffKill = true;
        child.WriteOutput(new byte[Settings.JpegCapBytes + 1]);
        await FakeStillChild.OutcomeOfAsync(child.Killed);

        await callOff.CancelAsync();
        child.Exit(FakeStillChild.KilledExit, []);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.JpegOversized));
    }

    /// <summary>
    /// A read that failed before its caller gave up is still that failure, though the caller left while the child was
    /// being ended.
    /// </summary>
    [Test]
    public async Task AnUnexpectedFailure_BeforeTheCallerGaveUp_IsStillThatFailure()
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        var child = _started.Single();
        var why = new NotSupportedException();
        await FailWithItsChildStuckAsync(capture, child, why);

        await callOff.CancelAsync();
        child.Exit(FakeStillChild.KilledExit, []);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.ReadFailed)
            .And.InnerException.SameAs(why));
    }

    /// <summary>A capture already called off starts no child.</summary>
    [Test]
    public async Task ACaptureAlreadyCalledOff_StartsNoChild()
    {
        var outcome = await FakeStillChild.OutcomeOfAsync(
            _camera.CaptureStillAsync(PictureRequest.Usual, new CancellationToken(true)));

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(_started, Is.Empty);
        });
    }

    /// <summary>A second capture while one runs is refused at once, starting no child of its own.</summary>
    [Test]
    public async Task ASecondCaptureWhileOneRuns_IsRefused_StartingNoChild()
    {
        var first = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);

        var second = await FakeStillChild.OutcomeOfAsync(
            _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.TypeOf<InvalidOperationException>());
            Assert.That(_started, Has.Count.EqualTo(1));
        });
        _started.Single().Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(first), Is.Null);
    }

    /// <summary>
    /// A cancelled capture throws only once its child is reaped, never while the child may still hold the camera, and
    /// the next capture then starts a child of its own.
    /// </summary>
    [Test]
    public async Task ACancelledCapture_ThrowsOnlyOnceItsChildIsReaped_AndTheNextCaptureRuns()
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        var child = _started.Single();
        child.ShrugsOffKill = true;

        await callOff.CancelAsync();
        await FakeStillChild.OutcomeOfAsync(child.Killed);
        await Task.Delay(Moment);
        Assert.That(capture.IsCompleted, Is.False, "the capture ended before its child was reaped");

        child.Exit(FakeStillChild.KilledExit, []);
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.InstanceOf<OperationCanceledException>());

        var next = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
    }

    /// <summary>A child that ends when killed but keeps its output open is reaped, never waiting for it.</summary>
    [Test]
    public async Task AChildWhoseOutputNeverEnds_IsStillReaped_OnceItEnds()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started.Single().KeepsOutputOpen = true;

        _clock.Advance(Settings.ColdTimeout);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// A child no kill ends is unreapable once the reap bound passes, and every capture after it fails at once,
    /// starting none, until it is seen gone; then the next capture starts a child again.
    /// </summary>
    [Test]
    public async Task AnUnreapableChild_FailsEveryNextCaptureAtOnce_StartingNone_UntilItIsGone()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var stuck = _started.Single();
        stuck.ShrugsOffKill = true;
        _clock.Advance(Settings.ColdTimeout);
        await FakeStillChild.OutcomeOfAsync(stuck.Killed);

        _clock.Advance(RpicamLimits.Provisional.ReapBound - TimeSpan.FromTicks(1));
        await Task.Delay(Moment);
        Assert.That(capture.IsCompleted, Is.False, "the child was called unreapable before its bound");
        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.Unreapable));

        var refused = await FakeStillChild.OutcomeOfAsync(
            _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.TypeOf<CaptureFailedException>()
                .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.Unreapable));
            Assert.That(_started, Has.Count.EqualTo(1));
        });

        stuck.Exit(FakeStillChild.KilledExit, []);
        var next = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        Assert.That(_started, Has.Count.EqualTo(2));
        _started[1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
    }

    /// <summary>
    /// The camera says it holds a child from the moment one can't be reaped until that one is seen gone, with no
    /// capture asked in between.
    /// </summary>
    [Test]
    public async Task HoldsAChild_UntilTheChildIsSeenGone()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var stuck = _started.Single();
        stuck.ShrugsOffKill = true;
        _clock.Advance(Settings.ColdTimeout);
        await FakeStillChild.OutcomeOfAsync(stuck.Killed);
        bool whileEnding = _camera.HoldsAChild;

        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        await FakeStillChild.OutcomeOfAsync(capture);
        bool onceUnreapable = _camera.HoldsAChild;
        stuck.Exit(FakeStillChild.KilledExit, []);
        bool onceGone = _camera.HoldsAChild;

        Assert.Multiple(() =>
        {
            Assert.That(whileEnding, Is.False);
            Assert.That(onceUnreapable, Is.True);
            Assert.That(onceGone, Is.False);
            Assert.That(stuck.IsDisposed, Is.True);
        });
    }

    /// <summary>A cancel whose child can't be reaped throws unreapable, never a plain cancellation.</summary>
    [Test]
    public async Task ACancelWhoseChildCannotBeReaped_ThrowsUnreapable_NotCancelled()
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        var stuck = _started.Single();
        stuck.ShrugsOffKill = true;

        await callOff.CancelAsync();
        await FakeStillChild.OutcomeOfAsync(stuck.Killed);
        _clock.Advance(RpicamLimits.Provisional.ReapBound);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.Unreapable));
    }

    /// <summary>A disposed adapter lets its unreaped child go, and refuses any capture after.</summary>
    [Test]
    public async Task ADisposedAdapter_LetsItsUnreapedChildGo_AndRefusesACapture()
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var stuck = _started.Single();
        stuck.ShrugsOffKill = true;
        _clock.Advance(Settings.ColdTimeout);
        await FakeStillChild.OutcomeOfAsync(stuck.Killed);
        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        await FakeStillChild.OutcomeOfAsync(capture);

        _camera.Dispose();
        var after = await FakeStillChild.OutcomeOfAsync(
            _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(stuck.IsDisposed, Is.True);
            Assert.That(after, Is.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>A camera whose child says these words on its errors as it starts, so they are read at once.</summary>
    private RpicamCameraHardware CameraWhoseChildSays(string words)
    {
        var start = FakeStillChild.StartingInto(_started);
        return new RpicamCameraHardware(Settings, RpicamLimits.Provisional, _clock, arguments =>
        {
            var child = start(arguments);
            _started[^1].WriteErrors(words);
            return child;
        });
    }

    /// <summary>
    /// Fails this capture's read with its child shrugging off the kill, and sees the child killed, never left running.
    /// </summary>
    private static async Task FailWithItsChildStuckAsync(Task capture, FakeStillChild child, Exception failure)
    {
        child.ShrugsOffKill = true;
        child.FailOutput(failure);
        await FakeStillChild.OutcomeOfAsync(Task.WhenAny(capture, child.Killed));
        Assert.That(child.Killed.IsCompleted, Is.True, "the capture ended with its child still running");
    }
}
