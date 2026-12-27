using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

/// <summary>
/// The Pi's last good number stands in while reads of its chip fail. It lets the camera go on, but it is no new
/// reading: it ends nothing, and it gets no younger.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class KeptNumberTests
{
    /// <summary>A temperature at which the camera is cool.</summary>
    private const double Cool = 40;

    /// <summary>A temperature at which the Pi's chip is only just cool enough again.</summary>
    private const double JustCool = 64;

    /// <summary>How many rounds it takes until a chip that was cool in each has been so for 2 minutes.</summary>
    private const int RoundsToGetCool = 13;

    private WatchBench _bench = null!;

    /// <summary>A watch that hasn't started.</summary>
    [SetUp]
    public void FitTheWatch() => _bench = new WatchBench();

    /// <summary>Lets go of what still hangs, and ends the watch.</summary>
    [TearDown]
    public Task EndTheWatchAsync() => _bench.EndAsync();

    /// <summary>
    /// Somebody asks for the open camera while a read of the Pi's chip is stuck. It opens at once, with no time going
    /// by, on the 50 from the round before.
    /// </summary>
    [Test]
    public async Task TheCameraOpensAtOnce_WhileAReadHangs()
    {
        var port = new PretendCameraFeedPort(_bench.Clock);
        var camera = new FedCameraHardware(port, new PretendCameraHardware(), _bench.Heat, FeedLimits.Provisional,
            _bench.Clock);
        await _bench.StartAsync();
        var hung = _bench.HangThePi();
        _bench.MoveToTheNextRound();
        await WatchBench.ReachAsync(hung);

        var opening = camera.OpenAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(port.OpenedAsync(1), "the camera wasn't opened while the read hangs");

        _bench.Clock.Advance(FeedBench.Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Null);
        Assert.That(await CameraBench.OutcomeOfAsync(camera.StopAsync()), Is.Null);
    }

    /// <summary>
    /// The Pi's chip has been cool for 100 seconds of its 2 minutes when some reads fail. The camera stays too warm all
    /// the while, and never unread. After two failures the next good number ends that. After three the last one was
    /// too old meanwhile, so the 2 minutes begin anew with the next.
    /// </summary>
    [TestCase(2, 130)]
    [TestCase(3, 260)]
    public async Task AKeptNumber_EndsNothing(int failedReads, int normalAt)
    {
        await GetCoolForAHundredSecondsAsync();
        _bench.Pi.FailReads();
        for (var second = 110; second < normalAt; second += 10)
        {
            if (second == 110 + failedReads * 10) _bench.Pi.Show(JustCool);
            Assert.That(await RunRoundWithAPhotoAsync(), Is.EqualTo(HeatStage.Warm), $"at {second} s");
        }

        _bench.Pi.Show(JustCool);
        Assert.That(await RunRoundWithAPhotoAsync(), Is.EqualTo(HeatStage.Normal), $"at {normalAt} s");
    }

    /// <summary>
    /// The same, but no read ever comes back again. The Pi's chip still counts as read when its last number is 32
    /// seconds old. A tick later it doesn't, which a camera without a number of its own shows by stopping.
    /// </summary>
    [Test]
    public async Task AKeptNumber_GetsNoYounger()
    {
        await GetCoolForAHundredSecondsAsync();
        _bench.TakePhoto(celsius: null);

        await _bench.RunRoundWithTheReadStuckAsync();
        await _bench.RunRoundAsync();
        await _bench.RunRoundAsync();
        _bench.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(_bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.Warm), "at 132 s");

        _bench.Clock.Advance(WatchBench.OneTick);
        Assert.That(_bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.BothLost), "a tick later");
    }

    /// <summary>
    /// Has the Pi's chip too warm while the camera gets cool, and then at 64 °C in every round from 0 to 100 seconds.
    /// </summary>
    private async Task GetCoolForAHundredSecondsAsync()
    {
        _bench.Pi.Show(70);
        await _bench.StartAsync();
        for (var round = 0; round < RoundsToGetCool; round++) await RunRoundWithAPhotoAsync();

        _bench.Pi.Show(JustCool);
        for (var second = 0; second <= 100; second += 10)
            Assert.That(await RunRoundWithAPhotoAsync(), Is.EqualTo(HeatStage.Warm), $"at {second} s");
    }

    /// <summary>Goes through one round and takes a cool photo after it, and says what the camera may do then.</summary>
    private async Task<HeatStage?> RunRoundWithAPhotoAsync()
    {
        await _bench.RunRoundAsync();
        return _bench.TakePhoto(Cool);
    }
}
