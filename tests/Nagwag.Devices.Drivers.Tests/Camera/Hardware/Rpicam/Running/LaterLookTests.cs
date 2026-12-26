using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// Before every still but the first, the camera looks once whether another camera program runs, whoever started it,
/// and answers at once: beside one, or when it can't look, no child is started.
/// </summary>
public sealed class LaterLookTests
{
    private LookingCamera _camera = null!;

    /// <summary>A camera that has given a still before.</summary>
    [SetUp]
    public async Task TakeTheFirstStill() => _camera = await LookingCamera.AfterItsFirstStillAsync();

    /// <summary>Lets the camera go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// While a camera program runs that somebody else started, a still is refused at once as held elsewhere, naming it,
    /// and nothing is started beside it.
    /// </summary>
    [TestCase("rpicam-vid")]
    [TestCase("libcamera-still")]
    public async Task WhileAnotherCameraProgramRuns_NoneIsStarted(string name)
    {
        _camera.Answer = _ => CameraPrograms.OnTheBoard.FindAmong([new(1, "systemd"), new(4711, name)]);

        // The clock stands still, so an answer that waits for it never comes.
        var refusal = await _camera.RefusalOfAsync(_camera.AskAsync(), startsBefore: 1);

        Assert.That(refusal,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.HeldElsewhere).And.Property(nameof(CaptureFailedException.Detail))
                .EqualTo($"4711 {name}"));
    }

    /// <summary>A program that only has the camera's name in its own holds nothing back.</summary>
    [Test]
    public async Task ProgramsThatOnlySoundLikeOne_HoldNoStillBack()
    {
        _camera.Answer = _ => CameraPrograms.OnTheBoard.FindAmong([new(21, "my-rpicam-notes"), new(22, "rpicamera")]);

        await _camera.TakeAStillAsync();
    }

    /// <summary>
    /// A look that fails refuses its still at once as a start that failed, carrying why, and the next still comes.
    /// </summary>
    [Test]
    public async Task ALookThatFails_RefusesItsOwnStillAtOnce_AndTheNextOneComes()
    {
        var unreadable = new UnauthorizedAccessException();
        _camera.Answer = _ => throw unreadable;

        var refusal = await _camera.RefusalOfAsync(_camera.AskAsync(), startsBefore: 1);

        Assert.That(refusal,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.StartFailed).And.Property(nameof(Exception.InnerException)).SameAs(unreadable));

        _camera.Answer = _ => null;
        await _camera.TakeAStillAsync();
    }

    /// <summary>A look that hangs until its caller has left starts nothing, though it then finds none.</summary>
    [Test]
    public async Task ALookThatOutlastsItsCaller_StartsNothing()
    {
        using var hung = new ManualResetEventSlim();
        using var caller = new CancellationTokenSource();
        _camera.Answer = _ =>
        {
            hung.Wait(TimeSpan.FromMinutes(1));
            return null;
        };

        // The look holds its caller's thread, so it gets one of its own, as the device gives every call.
        var asked = Task.Run(() => _camera.AskAsync(caller.Token));
        await LookingCamera.UntilAsync(() => _camera.Looks == 2, "the look never began");
        await caller.CancelAsync();
        hung.Set();

        Assert.That(await _camera.RefusalOfAsync(asked, startsBefore: 1),
            Is.InstanceOf<OperationCanceledException>());
    }
}
