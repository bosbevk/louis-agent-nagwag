using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// A read of the heat sensor's line that failed is thrown once, even when the line reads well again before anybody
/// asks, and then nothing more is thrown for that sensor until a health check has shown it ok. The radar's line says
/// someone all the while, so a test sees whether its half still answers.
/// </summary>
public sealed class FailedReadTests
{
    /// <summary>What a read of both halves answers.</summary>
    private static readonly (PresenceReading?, DevicePart?, PartReason?) BothHalves =
        (new PresenceReading(new RadarReading(true, null), new HeatReading(false)), null, null);

    /// <summary>What a read that throws the heat sensor's failed read gives.</summary>
    private static readonly (PresenceReading?, DevicePart?, PartReason?) TheHeatSensorsFault =
        (null, DevicePart.HeatSensor, PartReason.NoResponse);

    private BenchClock _clock = null!;
    private PretendSensorLine _pir = null!;
    private PretendSensorLine _radarOut = null!;
    private PresenceSensorDriver _driver = null!;
    private int _readsDue;

    /// <summary>A driver within the limits it has on the device, not yet started.</summary>
    [SetUp]
    public void MakeTheDriver()
    {
        _clock = new BenchClock(new DateTimeOffset(2026, 12, 24, 22, 0, 0, TimeSpan.Zero));
        _pir = new PretendSensorLine();
        _radarOut = new PretendSensorLine();
        _radarOut.Set(true);
        _driver = new PresenceSensorDriver(_pir, _radarOut, new PretendRadarPort(), PresenceLimits.Provisional,
            new RecordingPresenceJournal(), _clock);
    }

    /// <summary>Lets the driver go, so its loops end.</summary>
    [TearDown]
    public async Task DisposeTheDriverAsync() => await _driver.DisposeAsync();

    /// <summary>One failed read between two asks is thrown at the second, and the next answers both halves.</summary>
    [Test]
    public async Task AFailedReadBetweenTwoAsks_IsThrownOnce()
    {
        await StartAsync();
        var before = await AskAsync();

        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync();
        await ReadTheLinesAsync();

        Assert.That((before, await AskAsync(), await AskAsync()),
            Is.EqualTo((BothHalves, TheHeatSensorsFault, BothHalves)));
    }

    /// <summary>
    /// A health check that runs after the failed read and before the ask shows the sensor ok, and the ask still throws.
    /// </summary>
    [Test]
    public async Task AHealthCheckBeforeTheAsk_DoesntForgetTheFailedRead()
    {
        await StartAsync();
        await AskAsync();

        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync();
        var shown = await HeatHealthAsync();

        Assert.That((shown, await AskAsync()), Is.EqualTo((PartHealth.Ok(DevicePart.HeatSensor), TheHeatSensorsFault)));
    }

    /// <summary>
    /// Three failed reads in a row, thrown at the first, are over once a check has shown the sensor ok: nothing is
    /// thrown for the other two.
    /// </summary>
    [Test]
    public async Task ASpellThrownAtItsFirstFailure_IsOverAfterACheckShowsItOk()
    {
        await StartAsync();
        await AskAsync();

        await ReadTheLinesAsync(fails: true);
        var atTheFirst = await AskAsync();
        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync();
        var shown = await HeatHealthAsync();

        Assert.That((atTheFirst, shown, await AskAsync()),
            Is.EqualTo((TheHeatSensorsFault, PartHealth.Ok(DevicePart.HeatSensor), BothHalves)));
    }

    /// <summary>
    /// A line that fails every other read for 25 seconds, with no check in between, costs the radar one ask: every
    /// other answers.
    /// </summary>
    [Test]
    public async Task ALineFailingEveryOtherRead_CostsTheRadarOneAsk()
    {
        await StartAsync();
        await AskAsync();
        List<(PresenceReading?, DevicePart?, PartReason?)> asks = [];

        for (var read = 1; read <= 250; read++)
        {
            await ReadTheLinesAsync(fails: read % 2 == 1);
            if (read % 5 == 0) asks.Add(await AskAsync());
        }

        Assert.That(asks, Is.EqualTo(Enumerable.Repeat(BothHalves, 49).Prepend(TheHeatSensorsFault)));
    }

    /// <summary>Once a check has shown the sensor ok again, a new failed read is thrown like the first.</summary>
    [Test]
    public async Task AfterACheckShowsItOk_ANewFailedReadIsThrown()
    {
        await StartAsync();
        await AskAsync();
        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync();
        var first = await AskAsync();

        await HeatHealthAsync();
        await ReadTheLinesAsync(fails: true);
        await ReadTheLinesAsync();

        Assert.That((first, await AskAsync()), Is.EqualTo((TheHeatSensorsFault, TheHeatSensorsFault)));
    }

    /// <summary>
    /// A read that failed before the sensor was ever seen ok is no turn for the worse, so a check or an ask that then
    /// finds the sensor ok throws nothing for it.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AFailedReadBeforeTheSensorWasEverOk_IsNeverThrown(bool aCheckComesFirst)
    {
        _pir.FailReads();
        await StartAsync();
        await ReadTheLinesAsync();

        if (aCheckComesFirst) await HeatHealthAsync();

        Assert.That((await AskAsync(), await AskAsync()), Is.EqualTo((BothHalves, BothHalves)));
    }

    /// <summary>Starts the driver, which reads both lines once.</summary>
    private async Task StartAsync()
    {
        await _driver.QualifyAsync(CancellationToken.None);
        _readsDue = 1;
    }

    /// <summary>Has the driver read both lines once more, the heat sensor's low or failing.</summary>
    private async Task ReadTheLinesAsync(bool fails = false)
    {
        if (fails) _pir.FailReads();
        else _pir.Set(false);

        _clock.Advance(PresenceLimits.Provisional.LinesPeriod);
        _readsDue++;
        // Each line has a loop of its own, so neither count speaks for the other line.
        await LightsBench.EventuallyAsync(() => _pir.Reads >= _readsDue && _radarOut.Reads >= _readsDue);
    }

    /// <summary>The heat sensor's health, as a check answers it now.</summary>
    private async Task<PartHealth> HeatHealthAsync() =>
        (await _driver.CheckHealthAsync(CancellationToken.None))[1];

    /// <summary>What a read of the sensor gives now: both halves, or the part whose fault it throws and why.</summary>
    private async Task<(PresenceReading?, DevicePart?, PartReason?)> AskAsync()
    {
        try
        {
            return (await _driver.ReadAsync(CancellationToken.None), null, null);
        }
        catch (PartFailedException thrown)
        {
            return (null, thrown.Part, thrown.Reason);
        }
    }
}
