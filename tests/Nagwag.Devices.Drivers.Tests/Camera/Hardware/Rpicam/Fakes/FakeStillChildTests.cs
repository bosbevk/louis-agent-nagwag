using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Fakes;

/// <summary>
/// The fake child keeps its exit code to itself until it has ended, as a real process does, so an adapter that forgets
/// to wait for the end can't pass on it.
/// </summary>
public sealed class FakeStillChildTests
{
    /// <summary>How long real time is given for a capture that must not have finished yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>A child that runs refuses to tell its code, even after a kill, until it has really ended.</summary>
    [Test]
    public void ItsExitCode_IsRefusedWhileItRuns_AndToldOnceItEnded()
    {
        const int failing = 3;
        var started = new List<FakeStillChild>();
        using var child = FakeStillChild.StartingInto(started)([]);
        var played = started.Single();
        Assert.That(() => child.ExitCode, Throws.InvalidOperationException, "it told a code while it ran");

        played.ShrugsOffKill = true;
        child.Kill();
        Assert.That(() => child.ExitCode, Throws.InvalidOperationException, "it told a code though the kill failed");

        played.Exit(failing, []);
        Assert.That(child.ExitCode, Is.EqualTo(failing));
    }

    /// <summary>
    /// A child that wrote a whole still, closed its pipes and only then failed is waited for, and named by its failing
    /// exit.
    /// </summary>
    [Test]
    public async Task AChildThatClosesItsPipesBeforeItEnds_IsWaitedFor_AndNamedByItsExit()
    {
        var started = new List<FakeStillChild>();
        using var camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional,
            new FakeTimeProvider(), FakeStillChild.StartingInto(started), () => null);
        var capture = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        var child = started.Single();
        child.WriteOutput(FakeStillChild.Jpeg);
        child.CloseItsPipes();

        // An adapter that read the code now would have ended the capture.
        await Task.Delay(Moment);
        Assert.That(capture.IsCompleted, Is.False, "the capture ended before its child did");

        child.Exit(1, []);
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.ExitFailed));
    }
}
