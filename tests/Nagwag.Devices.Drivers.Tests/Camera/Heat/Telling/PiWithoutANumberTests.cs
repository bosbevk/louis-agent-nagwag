using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Watching;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Telling;

/// <summary>
/// The Pi's chip is told as unreadable from the very moment the camera is slowed for it, and as not read yet only while
/// a number may still be on its way.
/// </summary>
public sealed class PiWithoutANumberTests
{
    /// <summary>A camera that is slowed since nobody can tell how warm it is, and has never been stopped.</summary>
    private static readonly CameraHeatReply SlowedUnread =
        new(WarmthStage.Slowed, PartReason.HeatUnread, LastStop: null, SeesTheCameraOff: true);

    /// <summary>
    /// Every read fails after the one that said 60. That number stands for 32 seconds beside a camera that may do
    /// everything, and a tick later there is none, beside one that is slowed.
    /// </summary>
    [Test]
    public void TheLastNumber_StandsAsLongAsTheCameraGoesByIt()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.Pi.Say(60);
        told.Pi.StopAnswering();
        told.Clock.Advance(TimeSpan.FromSeconds(32));
        var (atItsAge, camera) = (told.PiChip, told.Camera);
        told.Clock.Advance(WatchBench.OneTick);

        Assert.That(atItsAge, Is.EqualTo(new ToldWarmth.Chip(60, TimeSpan.FromSeconds(32), null)));
        Assert.That(camera, Is.EqualTo(new CameraHeatReply(WarmthStage.Normal, null, null, SeesTheCameraOff: true)));
        Assert.That(told.PiChip, Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(told.Camera, Is.EqualTo(SlowedUnread));
    }

    /// <summary>
    /// Before the first round has read it, it is too early for the Pi's number. A first read that fails leaves nothing
    /// to wait for.
    /// </summary>
    [Test]
    public void BeforeTheFirstRound_ItIsTooEarly()
    {
        var told = new ToldWarmth();
        var before = told.PiChip;
        told.Heat.JudgePi(null);

        Assert.That(before, Is.EqualTo(Without(MissingTemperature.NotReadYet)));
        Assert.That(told.PiChip, Is.EqualTo(Without(MissingTemperature.Unreadable)));
    }

    /// <summary>
    /// A watch that can't start will never bring a number, so neither chip is said to be on its way. The limits of each
    /// are there all the same, and nobody sees whether the camera is off.
    /// </summary>
    [Test]
    public async Task AWatchThatCantStart_LeavesBothChipsUnreadable()
    {
        // One that was stopped before throws as it is started.
        var camera = new WatchedCamera();
        await camera.Watch.StopAsync();
        Assert.That(await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None)), Is.Not.Null);

        var warmth = camera.Driver.ReadWarmth();

        Assert.That(ToldWarmth.ChipOf(warmth, Thermometer.PiChip), Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(ToldWarmth.ChipOf(warmth, Thermometer.CameraChip),
            Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(warmth.Temperatures.Select(chip => chip.Limits), Is.EqualTo(new[]
        {
            new LimitsReply(warmFrom: 70, stopFrom: 75, coolUnder: 65),
            new LimitsReply(warmFrom: 48, stopFrom: 50, coolUnder: 45)
        }));
        Assert.That(warmth.Camera, Is.EqualTo(SlowedUnread with { SeesTheCameraOff = false }));
    }

    /// <summary>A chip with no number, for this reason.</summary>
    private static ToldWarmth.Chip Without(MissingTemperature missing) => new(null, null, missing);
}
