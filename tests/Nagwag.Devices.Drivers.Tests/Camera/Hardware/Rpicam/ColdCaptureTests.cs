using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// The camera stays cold, with the longer cold time, until a capture gives a whole still, whatever failed before it;
/// after that every capture has the warm time, for good.
/// </summary>
public sealed class ColdCaptureTests
{
    /// <summary>7 s cold and 5 s warm, two that differ, so a camera on the wrong one of them shows.</summary>
    private static readonly StillSettings Settings = new()
    {
        WarmTimeout = TimeSpan.FromSeconds(5),
        ColdTimeout = TimeSpan.FromSeconds(7)
    };

    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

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
            FakeStillChild.StartingInto(_started), () => null);
    }

    /// <summary>Lets the adapter go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// A first capture called off after 1 s that then ends badly leaves the camera cold, so a next of 6 s isn't cut
    /// off.
    /// </summary>
    [Test]
    public async Task AfterACancelledFirstCaptureThatEndsBadly_TheNextStillHasTheColdTime()
    {
        using var callOff = new CancellationTokenSource();
        var first = _camera.CaptureStillAsync(PictureRequest.Usual, callOff.Token);
        _clock.Advance(TimeSpan.FromSeconds(1));
        await callOff.CancelAsync();
        _started.Single().Exit(255, []);
        Assert.That(await FakeStillChild.OutcomeOfAsync(first), Is.TypeOf<CaptureFailedException>());

        var second = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(6));
        await Task.Delay(Moment);
        _started[1].Exit(0, FakeStillChild.Jpeg);

        Assert.That(await FakeStillChild.OutcomeOfAsync(second), Is.Null);
    }

    /// <summary>Once a still came back, a capture that hangs is killed at the warm time, not a tick before.</summary>
    [Test]
    public async Task AfterAStill_ACaptureThatHangs_IsKilledAtTheWarmTime()
    {
        await TakeAStillAsync();

        var hanging = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(Settings.WarmTimeout - Tick);
        await Task.Delay(Moment);
        Assert.That(_started[1].Killed.IsCompleted, Is.False, "killed before the warm time");
        _clock.Advance(Tick);

        Assert.That(await FakeStillChild.OutcomeOfAsync(hanging), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// A capture that fails after a still came back leaves the camera warm, so the next that hangs is still killed at
    /// the warm time.
    /// </summary>
    [Test]
    public async Task AfterAStill_AFailedOne_LeavesTheCameraWarm()
    {
        await TakeAStillAsync();
        var failed = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[1].Exit(255, []);
        Assert.That(await FakeStillChild.OutcomeOfAsync(failed), Is.TypeOf<CaptureFailedException>());

        var hanging = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(Settings.WarmTimeout);

        // Killed at the warm time: a camera gone cold again would leave this one running for the cold time.
        Assert.That(await FakeStillChild.OutcomeOfAsync(hanging), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// Captures refused by a held camera leave it cold, so a 6 s still after three of them comes back, and the
    /// capture after that has the warm time.
    /// </summary>
    [Test]
    public async Task CapturesRefusedForAHeldCamera_LeaveItCold_UntilAStillComes()
    {
        for (int refusal = 0; refusal < 3; refusal++)
        {
            var held = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
            _started[refusal].Exit(255, [], "ERROR: *** failed to acquire camera /base/soc/x ***\n");
            Assert.That(await FakeStillChild.OutcomeOfAsync(held), Is.TypeOf<CaptureFailedException>());
        }

        var slow = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(6));
        await Task.Delay(Moment);
        _started[3].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(slow), Is.Null);

        var warm = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(Settings.WarmTimeout);
        Assert.That(await FakeStillChild.OutcomeOfAsync(warm), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
    }

    /// <summary>A first capture that hangs is killed at the cold time, and not a tick before.</summary>
    [Test]
    public async Task AFirstCaptureThatHangs_IsKilledAtTheColdTime()
    {
        var hanging = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _clock.Advance(Settings.ColdTimeout - Tick);
        await Task.Delay(Moment);
        Assert.That(_started.Single().Killed.IsCompleted, Is.False, "killed before the cold time");
        _clock.Advance(Tick);

        Assert.That(await FakeStillChild.OutcomeOfAsync(hanging), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
        Assert.That(_started.Single().IsDisposed, Is.True);
    }

    /// <summary>Takes one whole still, so the camera is warm.</summary>
    private async Task TakeAStillAsync()
    {
        var still = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(still), Is.Null);
    }
}
