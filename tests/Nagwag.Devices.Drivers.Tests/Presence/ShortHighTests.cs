using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// The presence sensor's driver, within the limits it runs with on the device, over a heat sensor's line that goes
/// high only for a moment: a read that comes later still says the movement, and a line that fails takes it away.
/// </summary>
public sealed class ShortHighTests
{
    /// <summary>How far the clock moves at a time, finer than any high here, so a read sees its own moment.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(50);

    private static readonly TimeSpan LinesPeriod = PresenceLimits.Provisional.LinesPeriod;

    private BenchClock _clock = null!;
    private PretendSensorLine _pir = null!;
    private PretendSensorLine _radarOut = null!;
    private PresenceSensorDriver _driver = null!;
    private TimeSpan _passed;

    /// <summary>A driver started on two low lines, with a radar that says nothing.</summary>
    [SetUp]
    public async Task StartTheDriverAsync()
    {
        _clock = new BenchClock(new DateTimeOffset(2026, 12, 24, 22, 0, 0, TimeSpan.Zero));
        _pir = new PretendSensorLine();
        _radarOut = new PretendSensorLine();
        _passed = TimeSpan.Zero;
        _driver = new PresenceSensorDriver(_pir, _radarOut, new PretendRadarPort(), PresenceLimits.Provisional,
            new RecordingPresenceJournal(), _clock);
        await _driver.QualifyAsync(CancellationToken.None);
    }

    /// <summary>Lets the driver go, so its loops end.</summary>
    [TearDown]
    public async Task DisposeTheDriverAsync() => await _driver.DisposeAsync();

    /// <summary>
    /// A high of 150 ms that begins and ends inside half a second is said by a read at that half second's end, when the
    /// line has long been low again.
    /// </summary>
    [Test]
    public async Task AShortHigh_IsSaidByAReadAfterTheLineFell()
    {
        await PulseAsync();
        await PassUntilAsync(TimeSpan.FromMilliseconds(500));

        Assert.That(await SeesSomeoneAsync(), Is.True);
    }

    /// <summary>
    /// The sighting of a short high ends: two seconds after the line fell nobody is said to be there any more.
    /// </summary>
    [Test]
    public async Task AShortHighsSighting_Ends()
    {
        await PulseAsync();
        await PassUntilAsync(TimeSpan.FromSeconds(2));
        var whileHeld = await SeesSomeoneAsync();

        await PassUntilAsync(TimeSpan.FromSeconds(2.25));

        Assert.That((whileHeld, await SeesSomeoneAsync()), Is.EqualTo((true, false)));
    }

    /// <summary>
    /// A line that can't be read while a sighting is held takes the heat sensor's half away at once: the next read
    /// throws its fault, and its health gives no response.
    /// </summary>
    [Test]
    public async Task AFailedRead_WhileASightingIsHeld_TakesTheHalfAway()
    {
        await PulseAsync();
        await PassUntilAsync(TimeSpan.FromMilliseconds(500));
        var before = await SeesSomeoneAsync();

        _pir.FailReads();
        await PassUntilAsync(TimeSpan.FromSeconds(1));
        var onset = Assert.ThrowsAsync<PartFailedException>(() => _driver.ReadAsync(CancellationToken.None));
        var health = (await _driver.CheckHealthAsync(CancellationToken.None))[1];

        Assert.That((before, onset?.Part, onset?.Reason, health), Is.EqualTo((true, DevicePart.HeatSensor,
            PartReason.NoResponse,
            new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse))));
    }

    /// <summary>The stop ends the reading of the lines, at the pace they are read with on the device.</summary>
    [Test]
    public async Task TheStop_EndsTheReads()
    {
        await PassUntilAsync(TimeSpan.FromMilliseconds(500));

        using var deadline = new CancellationTokenSource(LightsBench.Wait);
        await _driver.StopAsync(deadline.Token);
        var readsAtTheStop = (_pir.Reads, _radarOut.Reads);
        _clock.Advance(LinesPeriod * 4);

        // Nothing should happen now; a loop still running would read the lines in this moment.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((_pir.Reads, _radarOut.Reads), Is.EqualTo(readsAtTheStop));
    }

    /// <summary>The heat sensor's line goes high 100 ms after the start and falls 150 ms later.</summary>
    private async Task PulseAsync()
    {
        await PassUntilAsync(TimeSpan.FromMilliseconds(100));
        _pir.Set(true);
        await PassUntilAsync(TimeSpan.FromMilliseconds(250));
        _pir.Set(false);
    }

    /// <summary>
    /// Moves the clock to that long after the start, and at each step waits until the driver has made every read of its
    /// lines that is due by then.
    /// </summary>
    private async Task PassUntilAsync(TimeSpan sinceTheStart)
    {
        while (_passed < sinceTheStart)
        {
            _clock.Advance(Step);
            _passed += Step;

            // The start read both lines once. The radar's line is read last, so once it has been read the heat sensor's
            // read before it has been taken in too.
            var due = 1 + (int)(_passed / LinesPeriod);
            await LightsBench.EventuallyAsync(() => _radarOut.Reads >= due);
        }
    }

    /// <summary>Whether a read of the driver now says the heat sensor senses someone.</summary>
    private async Task<bool> SeesSomeoneAsync() => (await _driver.ReadAsync(CancellationToken.None)).Heat.Detected;
}
