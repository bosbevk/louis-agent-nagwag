using System.ComponentModel;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Children;

/// <summary>
/// A program that couldn't be ended, at a moment when the system can't say whether it has gone: it counts as still
/// there, and everyone who asks the camera gets an answer.
/// </summary>
public sealed class KeptProgramTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));
    private readonly List<FakeStillChild> _started = [];

    /// <summary>
    /// The camera says it holds the program, its health says the module is down, and its stop comes back and says a
    /// program outlived it. Once the system answers again that it has gone, the camera holds none.
    /// </summary>
    [Test]
    public async Task AProgramNobodyCanAnswerFor_CountsAsStillThere_UntilItIsSeenGone()
    {
        var settings = new StillSettings();
        using var hardware = new RpicamCameraHardware(settings, RpicamLimits.Provisional, _clock,
            FakeStillChild.StartingInto(_started), () => null);
        var journal = new RecordingCameraJournal();
        var driver = new CameraDriver(hardware, QuietWatch.BuildBesideACoolPi(_clock), journal, _clock);
        journal.Follow(driver);
        var qualifying = driver.QualifyAsync(CancellationToken.None);
        _started.Single().Exit(0, FakeStillChild.CoolStill);
        await CameraBench.OutcomeOfAsync(qualifying);

        var stuck = await LeaveAStuckProgramAsync(driver, settings.WarmTimeout);
        stuck.HasExitedFailure = new Win32Exception();
        bool? held = null;
        Assert.That(() => held = hardware.HoldsAChild, Throws.Nothing);
        IReadOnlyList<PartHealth> health = [];
        Assert.That(async () => health = await driver.CheckHealthAsync(CancellationToken.None), Throws.Nothing);
        var stop = await CameraBench.OutcomeOfAsync(driver.StopAsync(CancellationToken.None));

        stuck.HasExitedFailure = null;
        stuck.Exit(FakeStillChild.KilledExit, []);

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.True);
            Assert.That(health.Single(part => part.Part == DevicePart.CameraModule).Reason,
                Is.EqualTo(PartReason.CannotClose));
            Assert.That(stop, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(journal.Findings, Has.Member(CameraFinding.ChildOutlivedStop));
            Assert.That(hardware.HoldsAChild, Is.False);
        });
    }

    /// <summary>Takes a picture whose program hangs and that no kill ends, and gives that program.</summary>
    private async Task<FakeStillChild> LeaveAStuckProgramAsync(CameraDriver driver, TimeSpan itsTime)
    {
        var picture = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        var stuck = _started[^1];
        stuck.ShrugsOffKill = true;

        _clock.Advance(itsTime);
        await CameraBench.OutcomeOfAsync(stuck.Killed);
        _clock.Advance(RpicamLimits.Provisional.ReapBound);
        await CameraBench.OutcomeOfAsync(picture);
        return stuck;
    }
}
