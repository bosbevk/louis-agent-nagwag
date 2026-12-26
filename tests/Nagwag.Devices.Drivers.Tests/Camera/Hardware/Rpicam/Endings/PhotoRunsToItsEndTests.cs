using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Endings;

/// <summary>
/// A photo that is called off isn't cut short: its program runs on until it ends by itself or its own time is over,
/// and only then is it killed. Whoever called it off gets no picture, and hears so once the program is gone.
/// </summary>
public sealed class PhotoRunsToItsEndTests
{
    /// <summary>A time of its own for a warm camera, so a camera that is cold shows.</summary>
    private static readonly StillSettings Settings = new()
    {
        WarmTimeout = TimeSpan.FromSeconds(5),
        ColdTimeout = TimeSpan.FromSeconds(7)
    };

    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for a kill or an end that must not have come yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private FakeTimeProvider _clock = null!;
    private List<FakeStillChild> _started = null!;
    private RpicamCameraHardware _camera = null!;
    private CancellationTokenSource _callOff = null!;

    /// <summary>A fresh camera over fake programs, on its own fake clock, and a caller who can leave.</summary>
    [SetUp]
    public void MakeTheCamera()
    {
        _clock = new FakeTimeProvider();
        _started = [];
        _camera = CameraWith(Settings);
        _callOff = new CancellationTokenSource();
    }

    /// <summary>Lets the camera and the caller go.</summary>
    [TearDown]
    public void DisposeTheCamera()
    {
        _camera.Dispose();
        _callOff.Dispose();
    }

    /// <summary>
    /// A photo called off at once runs on to its end at 4.1 s, and its caller hears then that it was called off. The
    /// next caller gets a photo of their own.
    /// </summary>
    [Test]
    public async Task APhotoCalledOff_IsNeverKilledWhileItWorks()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, _callOff.Token);
        var program = _started.Single();

        await _callOff.CancelAsync();
        _clock.Advance(TimeSpan.FromSeconds(4.1));
        await Task.Delay(Moment);
        bool endedBeforeItsProgram = photo.IsCompleted;
        int killsWhileItWorked = program.Kills;
        program.Exit(0, FakeStillChild.Jpeg);
        var outcome = await FakeStillChild.OutcomeOfAsync(photo);
        var next = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.JpegWithThumbnail);

        Assert.Multiple(() =>
        {
            Assert.That(killsWhileItWorked, Is.Zero, "the program was killed while it worked");
            Assert.That(endedBeforeItsProgram, Is.False, "the caller heard back before the program was gone");
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(program.IsDisposed, Is.True);
            Assert.That(_started, Has.Count.EqualTo(2));
        });
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
        Assert.That((await next).Jpeg, Is.EqualTo(FakeStillChild.JpegWithThumbnail));
    }

    /// <summary>
    /// A photo called off at 2 s whose program hangs is killed at its own 7 s, once and not a tick sooner, and named
    /// timed out: a program that hung is never taken for a caller who left.
    /// </summary>
    [Test]
    public async Task APhotoCalledOffThatHangs_IsKilledAtItsOwnTime_AndIsTimedOut()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, _callOff.Token);
        var program = _started.Single();
        _clock.Advance(TimeSpan.FromSeconds(2));

        await _callOff.CancelAsync();
        _clock.Advance(TimeSpan.FromSeconds(5) - Tick);
        await Task.Delay(Moment);
        int killsBeforeItsTime = program.Kills;
        _clock.Advance(Tick);
        var cause = await CauseOfAsync(photo);

        Assert.Multiple(() =>
        {
            Assert.That(killsBeforeItsTime, Is.Zero, "killed before its own time was over");
            Assert.That(program.Kills, Is.EqualTo(1));
            Assert.That(cause, Is.EqualTo(CameraCause.TimedOut));
        });
    }

    /// <summary>
    /// A photo called off whose program then ends badly is that failure, never a plain cancellation, so a broken
    /// camera doesn't count as fine.
    /// </summary>
    [TestCase("", CameraCause.ExitFailed)]
    [TestCase("ERROR: *** failed to acquire camera /base/soc/x ***\n", CameraCause.HeldElsewhere)]
    public async Task APhotoCalledOffThatEndsBadly_IsNamedByItsCause(string said, CameraCause cause)
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, _callOff.Token);

        await _callOff.CancelAsync();
        _started.Single().Exit(255, [], said);

        Assert.That(await CauseOfAsync(photo), Is.EqualTo(cause));
    }

    /// <summary>
    /// A photo called off whose program hangs, and which even the kill at 7 s doesn't end, is unreapable at 9 s, and
    /// the next caller starts no second program beside it.
    /// </summary>
    [Test]
    public async Task APhotoCalledOffThatNoKillEnds_IsUnreapable_AndStartsNoSecondProgram()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, _callOff.Token);
        var stuck = _started.Single();
        stuck.ShrugsOffKill = true;

        await _callOff.CancelAsync();
        _clock.Advance(Settings.ColdTimeout - Tick);
        await Task.Delay(Moment);
        int killsBeforeItsTime = stuck.Kills;
        _clock.Advance(Tick);
        await FakeStillChild.OutcomeOfAsync(stuck.Killed);
        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        var cause = await CauseOfAsync(photo);
        var next = await CauseOfAsync(_camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(killsBeforeItsTime, Is.Zero, "killed before its own time was over");
            Assert.That(cause, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(next, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(_started, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// The very first photo, called off but come whole, has warmed the camera all the same, so the next one that hangs
    /// is killed at the warm time and not a tick sooner.
    /// </summary>
    [Test]
    public async Task AFirstPhotoCalledOffThatComesWhole_LeavesTheCameraWarm()
    {
        var first = _camera.CaptureStillAsync(PictureRequest.Usual, _callOff.Token);
        await _callOff.CancelAsync();
        _started.Single().Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(first), Is.InstanceOf<OperationCanceledException>());

        var hanging = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(Settings.WarmTimeout - Tick);
        await Task.Delay(Moment);
        Assert.That(_started[^1].Kills, Is.Zero, "killed before the warm time");
        _clock.Advance(Tick);
        await Task.Delay(Moment);

        Assert.That(_started[^1].Kills, Is.EqualTo(1), "the camera was still cold");
        Assert.That(await CauseOfAsync(hanging), Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// With the shipped numbers a usual photo on a warm camera has 7 s: a slow one that comes at 6.9 s is taken, and
    /// one that hangs is killed at 7.
    /// </summary>
    [Test]
    public async Task AUsualPhotoOnAWarmCamera_HasSevenSeconds()
    {
        using var camera = CameraWith(new StillSettings());
        await TakeAsync(camera, after: TimeSpan.Zero);

        await TakeAsync(camera, after: TimeSpan.FromSeconds(6.9));
        var hanging = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(7) - Tick);
        await Task.Delay(Moment);
        Assert.That(_started[^1].Kills, Is.Zero, "killed before 7 s");
        _clock.Advance(Tick);

        Assert.That(await CauseOfAsync(hanging), Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>Takes one whole usual photo whose program ends this long after it began.</summary>
    private async Task TakeAsync(RpicamCameraHardware camera, TimeSpan after)
    {
        var photo = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(after);
        await Task.Delay(Moment);
        _started[^1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(photo), Is.Null, $"the photo that took {after}");
    }

    /// <summary>Why this photo failed, or none when it came or was only called off.</summary>
    private static async Task<CameraCause?> CauseOfAsync(Task photo) =>
        (await FakeStillChild.OutcomeOfAsync(photo) as CaptureFailedException)?.Cause;

    /// <summary>A camera with these settings, on the test's clock, its programs kept in the test's list.</summary>
    private RpicamCameraHardware CameraWith(StillSettings settings) =>
        new(settings, RpicamLimits.Provisional, _clock, FakeStillChild.StartingInto(_started), () => null);
}
