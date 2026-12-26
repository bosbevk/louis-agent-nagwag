using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Endings;

/// <summary>
/// A failure nobody foresaw while a photo is read never kills a program that may still be starting the camera: it runs
/// on to its own end or its own time, and only then is the caller told of the failure.
/// </summary>
public sealed class UnforeseenFailureTests
{
    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for a kill or an end that must not have come yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private readonly NotSupportedException _unforeseen = new();
    private FakeTimeProvider _clock = null!;
    private List<FakeStillChild> _started = null!;
    private RpicamCameraHardware _camera = null!;

    /// <summary>A fresh camera with the shipped numbers over fake programs, on its own fake clock.</summary>
    [SetUp]
    public void MakeTheCamera()
    {
        _clock = new FakeTimeProvider();
        _started = [];
        _camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, _clock,
            FakeStillChild.StartingInto(_started), () => null);
    }

    /// <summary>Lets the camera go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// A photo whose reading fails at 1 s keeps its caller waiting and the camera busy until its program's own 7 s are
    /// over, when the program is killed once; and only then does it fail, with that failure underneath.
    /// </summary>
    [Test]
    public async Task ItsProgram_IsKilledOnlyAtItsOwnTime_AndTheCameraIsBusyUntilThen()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var program = _started.Single();
        _clock.Advance(TimeSpan.FromSeconds(1));
        program.FailOutput(_unforeseen);
        await FakeStillChild.OutcomeOfAsync(program.EndAwaited);

        _clock.Advance(TimeSpan.FromSeconds(6) - Tick);
        await Task.Delay(Moment);
        Assert.Multiple(() =>
        {
            Assert.That(program.Kills, Is.Zero, "killed before its own time was over");
            Assert.That(photo.IsCompleted, Is.False, "the caller heard back before the program was gone");
        });
        var second = await FakeStillChild.OutcomeOfAsync(
            _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
        _clock.Advance(Tick);
        var outcome = await FakeStillChild.OutcomeOfAsync(photo);

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.TypeOf<InvalidOperationException>(), "the camera took a second photo meanwhile");
            Assert.That(program.Kills, Is.EqualTo(1));
            Assert.That(program.IsDisposed, Is.True);
        });
        AssertItFailedAs(outcome, CameraCause.ReadFailed);
    }

    /// <summary>
    /// A program that ends by itself at 2 s ends the photo then, not at its 7 s, with the same failure; and the next
    /// photo is taken.
    /// </summary>
    [Test]
    public async Task AProgramThatEndsByItself_EndsThePhotoThen()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var program = _started.Single();
        program.FailOutput(_unforeseen);
        await FakeStillChild.OutcomeOfAsync(program.EndAwaited);

        _clock.Advance(TimeSpan.FromSeconds(2));
        await Task.Delay(Moment);
        int killsBeforeItsEnd = program.Kills;
        program.Exit(0, FakeStillChild.Jpeg);
        var outcome = await FakeStillChild.OutcomeOfAsync(photo);

        Assert.That(killsBeforeItsEnd, Is.Zero, "killed before it had ended");
        AssertItFailedAs(outcome, CameraCause.ReadFailed);
        var next = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
    }

    /// <summary>
    /// When the wait for the program's end is what fails, only its time is left to go by, so it isn't killed before
    /// its 7 s either.
    /// </summary>
    [Test]
    public async Task WhenTheWaitForItsEndFails_ItIsKilledOnlyAtItsOwnTime()
    {
        var photo = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var program = _started.Single();
        program.WaitFailure = _unforeseen;
        program.CloseItsPipes();
        await FakeStillChild.OutcomeOfAsync(program.EndAwaited);

        _clock.Advance(TimeSpan.FromSeconds(7) - Tick);
        await Task.Delay(Moment);
        int killsBeforeItsTime = program.Kills;
        _clock.Advance(Tick);
        var outcome = await FakeStillChild.OutcomeOfAsync(photo);

        Assert.Multiple(() =>
        {
            Assert.That(killsBeforeItsTime, Is.Zero, "killed before its own time was over");
            Assert.That(program.Kills, Is.EqualTo(1));
        });

        // Nobody can see it go either, so it counts as one that may still hold the camera.
        AssertItFailedAs(outcome, CameraCause.Unreapable);
    }

    /// <summary>A photo that failed for this cause, with the failure nobody foresaw underneath.</summary>
    private void AssertItFailedAs(Exception? outcome, CameraCause cause) =>
        Assert.That(outcome, Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(cause)
            .And.InnerException.SameAs(_unforeseen));
}
