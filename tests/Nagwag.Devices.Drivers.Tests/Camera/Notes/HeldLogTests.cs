using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Watching;

namespace Nagwag.Devices.Drivers.Tests.Camera.Notes;

/// <summary>
/// A log that hangs for good holds up nothing of the camera: no round of the heat's watch, so a Pi that gets too hot
/// later still stops it, and no photo, health check or trial.
/// </summary>
public sealed class HeldLogTests
{
    /// <summary>How long real time is given for the module to say what the test waits for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    // Made anew, so a test whose camera never came lets go of none before it.
    private WatchedCamera _camera = new();

    /// <summary>Lets the log go.</summary>
    [TearDown]
    public void LetTheLogGo() => _camera.Journal.LetGo();

    /// <summary>
    /// The log hangs over the line of a round that broke. In the next round the Pi is at 80. The camera, resting or
    /// open, is stopped for it, says so, and takes no photo.
    /// </summary>
    [Test]
    public async Task ThePiTooHotInALaterRound_StopsTheCamera([Values] bool isOpen)
    {
        _camera = isOpen ? (await WatchedCamera.OpenAsync()).Camera : await WatchedCamera.QualifiedAsync();
        await HangTheLogInARoundAsync(isOpen);

        if (isOpen) await _camera.RunOnToJustBeforeTheNextRoundAsync();
        _camera.Pi.Show(80);
        _camera.MoveToTheNextRound();
        var module = await ModuleOnceTooHotAsync();
        Assert.That(module,
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated)));

        if (isOpen) await _camera.AssertClosesNowAsync();
        var used = _camera.Used;
        var photo = await CameraBench.OutcomeOfAsync(Task.Run(_camera.AskForAPhotoAsync));
        Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(_camera.Used, Is.EqualTo(used), "what the refused photo asked of the camera");
    }

    /// <summary>
    /// The log hangs over a photo's line. The next photo, which fails, a health check and the trial that proves the
    /// camera again are each answered all the same. Then the log goes on and throws at every line, and it still gets
    /// each of them, in order.
    /// </summary>
    [Test]
    public async Task CallsBesideALogThatHangs_AreAnswered_AndToldInOrder()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Journal.Hang();
        Exception? photo, failed, trial;
        PartHealth? broken;
        try
        {
            // Each on a thread of its own and for so long only, so one that waits for the log fails the test.
            photo = await CameraBench.OutcomeOfAsync(Task.Run(TakeAPhotoAsync));
            bench.Hardware.Fail(CameraCause.ExitFailed);
            failed = await CameraBench.OutcomeOfAsync(Task.Run(TakeAPhotoAsync));
            broken = await Task.Run(() => bench.HealthOfAsync(DevicePart.CameraModule)).WaitAsync(Patience);
            bench.Hardware.Mend();
            bench.Clock.Advance(CameraModuleState.FailureHoldOff);
            trial = await CameraBench.OutcomeOfAsync(
                Task.Run(() => bench.Driver.TakeTrialAsync(CancellationToken.None)));
        }
        finally
        {
            bench.Journal.Break();
            bench.Journal.LetGo();
        }

        Assert.That((photo, trial), Is.EqualTo(((Exception?)null, (Exception?)null)), "the photo and the trial");
        Assert.That(failed, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
        Assert.That(broken?.Condition, Is.EqualTo(PartCondition.Unavailable));
        Assert.That(bench.Journal.Findings, Is.EqualTo(new[]
        {
            CameraFinding.SensorTimeMissing, CameraFinding.StillFailed, CameraFinding.ModuleProvedAgain
        }));

        Task TakeAPhotoAsync() => bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
    }

    /// <summary>
    /// Goes through a round that breaks, and whose line hangs in the log for good, and mends what broke it.
    /// </summary>
    private async Task HangTheLogInARoundAsync(bool isOpen)
    {
        if (isOpen) await _camera.RunOnToJustBeforeTheNextRoundAsync();
        _camera.Journal.Hang();
        _camera.Looked.LookFault = new IOException();

        var look = await _camera.BeginTheNextRoundAsync();
        look.LetGo();
        await WatchBench.AssertBecomesAsync(() => _camera.Journal.Findings.Contains(CameraFinding.RoundBroke),
            "the broken round was never told");
        _camera.Looked.LookFault = null;
    }

    /// <summary>What the module says once it says it is too hot, or what it still says when it never does.</summary>
    private async Task<PartHealth> ModuleOnceTooHotAsync()
    {
        long since = TimeProvider.System.GetTimestamp();
        PartHealth module;
        do
        {
            module = await _camera.ModuleAsync();
            await Task.Yield();
        } while (module.Reason is not PartReason.Overheated && TimeProvider.System.GetElapsedTime(since) < Patience);

        return module;
    }
}
