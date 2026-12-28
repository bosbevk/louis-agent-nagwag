using LouisAgent.Choices;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut.Rounds;

/// <summary>
/// The whole service at its shortest refresh period, with a camera whose every health check hangs for its whole
/// deadline, so the next round is due as soon as one ends.
/// </summary>
public sealed class HungCheckRoundsTests
{
    /// <summary>How many checks hang, one after another, before somebody comes.</summary>
    private const int Rounds = 8;

    /// <summary>How far the clock moves at a time.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(500);

    /// <summary>The shortest refresh period, as long as a check may take.</summary>
    private static readonly TimeSpan Period = HealthOptions.RefreshPeriodRange.Least;

    /// <summary>The rounds never overlap, and whoever comes meanwhile is noticed and has their picture taken.</summary>
    [Test]
    public async Task RoundsThatHangBackToBack_NeverPileUp_AndHoldUpNobody()
    {
        // A sweep that rests for the whole test, since a turn of the head in the very instant a check is given up is
        // refused, and which of the two comes first there is the machine's to say.
        var camera = new HungCheckCamera();
        await using var scenario = new CameraScenario(camera,
            $"--{HealthOptions.KeyOf(nameof(HealthOptions.RefreshPeriod))}={Period}",
            $"--{ControllerOptions.KeyOf(nameof(ControllerOptions.SweepDwell))}=01:00:00");
        await scenario.StartWatchingAsync();
        camera.HangChecks();

        await PassTheRoundsAsync(scenario, camera);
        await scenario.WalkToDetectionAsync();
        var photo = await scenario.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask()
            .WaitAsync(CameraScenario.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(camera.MostAtOnce, Is.EqualTo(1));
            Assert.That(scenario.States.Current, Is.EqualTo(OperatingState.Detection));
            Assert.That(photo.IsError, Is.Not.True);
        });
    }

    /// <summary>Lets time pass until that many checks have hung, never past a presence read still at work.</summary>
    private static async Task PassTheRoundsAsync(CameraScenario scenario, HungCheckCamera camera)
    {
        // A round that begins before the last check has quite ended leaves the camera out, so a check may come a period
        // later than it could, but never more than that.
        var readDeadline = new PresenceOptions().ReadDeadline;
        var longest = Period * 2 * (Rounds + 1);
        for (var passed = TimeSpan.Zero; camera.Hung < Rounds; passed += Step)
        {
            Assert.That(passed, Is.LessThan(longest), $"Only {camera.Hung} checks hung.");
            await scenario.PassTimeAsync(Step);
            await ControllerRig.UntilAsync(() => !scenario.Clock.Runs(readDeadline), "The end of the presence read");
        }
    }
}
