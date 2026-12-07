using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The refresher asks no driver before the start signal opens, then checks every part once each refresh period on
/// the device's clock, never at once, and a stop ends its wait and its timer cleanly.
/// </summary>
public class HealthRefresherTests
{
    /// <summary>The refresh period, the settings' default.</summary>
    private static readonly TimeSpan Period = new HealthOptions().RefreshPeriod;

    /// <summary>The smallest step the clock can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long a test waits for the refresher to do what it should.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    private CountingHealthDriver _driver = null!;
    private WatchedClock _clock = null!;
    private StartupSignal _signal = null!;
    private HealthRefresher _refresher = null!;

    /// <summary>A refresher over a camera's register, its every part answered by one counting driver.</summary>
    [SetUp]
    public void SetUp()
    {
        _driver = new CountingHealthDriver(
            DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
            DevicePart.HeatSensor, DevicePart.Speaker);
        _clock = new WatchedClock();
        _signal = new StartupSignal();

        HealthRegister.Source source = new(_driver, [.. CameraWithoutTheThermalSensor]);
        var register = new HealthRegister(DeviceProfile.Camera, [source], NullLogger<HealthRegister>.Instance);
        _refresher = new HealthRefresher(_signal, register, Options.Create(new HealthOptions()), _clock);
    }

    /// <summary>The refresher is stopped and let go, whatever the test left running.</summary>
    [TearDown]
    public async Task TearDown()
    {
        await _refresher.StopAsync(CancellationToken.None);
        _refresher.Dispose();
    }

    /// <summary>Before the signal opens, no timer is made and no driver asked, however far the clock moves.</summary>
    [Test]
    public async Task BeforeTheSignalOpens_NoDriverIsAsked_HoweverFarTheClockMoves()
    {
        await _refresher.StartAsync(CancellationToken.None);

        _clock.Advance(Period * 10);

        Assert.Multiple(() =>
        {
            Assert.That(_clock.HasATimer, Is.False);
            Assert.That(_driver.Asked, Is.Zero);
        });
    }

    /// <summary>
    /// Once the signal opens, nothing is asked at once or a tick before the period ends, and exactly one refresh
    /// comes when it does.
    /// </summary>
    [Test]
    public async Task OnePeriodAfterTheSignal_EveryPartIsCheckedOnce()
    {
        var timerMade = await StartAndOpenAsync();

        _clock.Advance(Period - Tick);
        var early = _driver.Asked;
        _clock.Advance(Tick);
        var asked = await _driver.WasAskedAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(timerMade, Is.True);
            Assert.That(early, Is.Zero);
            Assert.That(asked, Is.True);
            Assert.That(_driver.Asked, Is.EqualTo(1));
        });
    }

    /// <summary>Each further period brings one more refresh, and only one.</summary>
    [Test]
    public async Task EachPeriod_BringsOneRefresh()
    {
        await StartAndOpenAsync();

        List<bool> asked = [];
        for (var period = 0; period < 3; period++)
        {
            _clock.Advance(Period);
            asked.Add(await _driver.WasAskedAsync(Patience));
        }

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.All.True);
            Assert.That(_driver.Asked, Is.EqualTo(3));
        });
    }

    /// <summary>A stop while the refresher waits for the signal ends the wait, with no failure.</summary>
    [Test]
    public async Task AStopBeforeTheSignal_EndsTheWaitCleanly()
    {
        await _refresher.StartAsync(CancellationToken.None);

        await _refresher.StopAsync(CancellationToken.None);

        Assert.That(_refresher.ExecuteTask!.Status, Is.EqualTo(TaskStatus.RanToCompletion));
    }

    /// <summary>A stop while the timer runs ends it, with no failure, and nothing is asked after it.</summary>
    [Test]
    public async Task AStopWhileTheTimerRuns_EndsItCleanly_AndNothingIsAskedAfter()
    {
        await StartAndOpenAsync();
        _clock.Advance(Period);
        await _driver.WasAskedAsync(Patience);

        await _refresher.StopAsync(CancellationToken.None);
        _clock.Advance(Period * 3);

        Assert.Multiple(() =>
        {
            Assert.That(_refresher.ExecuteTask!.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            Assert.That(_driver.Asked, Is.EqualTo(1));
        });
    }

    /// <summary>Every part of the camera but its thermal sensor.</summary>
    private static readonly HashSet<DevicePart> CameraWithoutTheThermalSensor =
    [
        DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.Speaker
    ];

    /// <summary>Starts the refresher, opens the signal, and waits for its timer to be made on the clock.</summary>
    private async Task<bool> StartAndOpenAsync()
    {
        await _refresher.StartAsync(CancellationToken.None);
        _signal.Open();
        return await _clock.TimerMadeAsync(Patience);
    }
}
