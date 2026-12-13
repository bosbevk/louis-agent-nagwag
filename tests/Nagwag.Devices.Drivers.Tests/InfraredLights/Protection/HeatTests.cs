using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Protection;

/// <summary>
/// Heat: a trip counted only when the lights may be its cause, an ambient hold otherwise, cooling after use, and
/// clearing only after verified cooling and its hold, with the LEDs still off.
/// </summary>
public sealed class HeatTests
{
    private const double Room = 25;
    private const double Warm = 60;
    private const double Hot = 80;

    private LightsBench _bench = null!;
    private InfraredLightsDriver _driver = null!;

    /// <summary>A fresh bench and an installed, qualified driver for each test.</summary>
    [SetUp]
    public async Task MakeTheBench()
    {
        _bench = new LightsBench();
        _driver = await _bench.InstalledAndQualifiedAsync();
    }

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// Over the limit with the marker clear and cooling closed is an ambient hold: on is refused until cooling and its
    /// hold, the lights show overheated, and the history isn't touched.
    /// </summary>
    [Test]
    public async Task HeatWithTheLightsNotItsCause_IsAnAmbientHold()
    {
        var saved = await File.ReadAllBytesAsync(_bench.HistoryPath);
        _bench.Hardware.Warm(Hot);
        await _bench.PassAsync();
        var hot = await LightsBench.HealthOf(_driver);
        _bench.Settle();
        Assert.That(async () => await _driver.TurnOnAsync(CancellationToken.None),
            Throws.TypeOf<PartFailedException>());

        _bench.Hardware.Warm(Room);
        await _bench.PassAsync(HoldPasses());

        Assert.Multiple(async () =>
        {
            Assert.That(hot, Is.EqualTo(Overheated()));
            Assert.That(_bench.Journal.Causes.Where(cause => cause != ProtectionCause.Installed),
                Is.EqualTo(new[] { ProtectionCause.AmbientHold }));
            Assert.That(await File.ReadAllBytesAsync(_bench.HistoryPath), Is.EqualTo(saved));
            Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(Ok()));
        });
    }

    /// <summary>Ambient holds, however many, never reach the lockout.</summary>
    [Test]
    public async Task RepeatedAmbientHolds_NeverLockOut()
    {
        for (var hold = 0; hold <= _bench.Hardware.Limits.TripsToLockout; hold++)
        {
            _bench.Hardware.Warm(Hot);
            await _bench.PassAsync();
            _bench.Hardware.Warm(Room);
            await _bench.PassAsync(HoldPasses());
        }

        Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(Ok()));
    }

    /// <summary>
    /// Heat while lit is a counted trip: the lights go dark, and clear after cooling and its hold with the LEDs off.
    /// </summary>
    [Test]
    public async Task HeatWhileLit_IsACountedTrip_ThatClearsDark()
    {
        await OnAsync();

        _bench.Hardware.Warm(Hot);
        await _bench.PassAsync();
        var tripped = await LightsBench.HealthOf(_driver);
        _bench.Hardware.Warm(Room);
        await _bench.PassAsync(HoldPasses());

        Assert.Multiple(async () =>
        {
            Assert.That(tripped, Is.EqualTo(Overheated()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.HeatTrip));
            Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(Ok()));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A heat trip whose off can't be proved, its switch held past the deadline, inhibits the lights, and verified
    /// cooling after it still leaves them locked out, since only a restart clears the inhibit.
    /// </summary>
    [Test]
    public async Task AHeatTripWhoseOffCantBeProved_StaysLockedOut_AfterCooling()
    {
        await OnAsync();
        var held = _bench.Hardware.Hold(Emulators.Lights.LightsCall.Switch);
        _bench.Hardware.Warm(Hot);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Time.Advance(_bench.Hardware.Limits.SwitchDeadline);
        await LightsBench.EventuallyAsync(() => _bench.Hardware.IsInhibited);
        held.Release();
        _bench.Hardware.Warm(Room);
        await _bench.PassAsync(HoldPasses());

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.HeatTrip));
            Assert.That(await LightsBench.HealthOf(_driver), Is.EqualTo(Locked()));
        });
        _bench.Settle();
    }

    /// <summary>Repeated heat trips reach the lockout, and a restart doesn't clear it.</summary>
    [Test]
    public async Task RepeatedHeat_IsALockout_ThatARestartKeeps()
    {
        for (var trip = 0; trip < _bench.Hardware.Limits.TripsToLockout; trip++)
        {
            await OnAsync();
            _bench.Hardware.Warm(Hot);
            await _bench.PassAsync();
            _bench.Hardware.Warm(Room);
            await _bench.PassAsync(HoldPasses());
        }

        var locked = await LightsBench.HealthOf(_driver);
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(locked, Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.RepeatedHeat));
        });
    }

    /// <summary>Over the limit after off, before the first cool reading, is a counted trip.</summary>
    [Test]
    public async Task HeatAfterOff_BeforeTheFirstCoolReading_IsACountedTrip()
    {
        await OffWarmAsync();

        _bench.Hardware.Warm(Hot);
        await _bench.PassAsync();

        Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.HeatTrip));
    }

    /// <summary>Over the limit after the first cool reading has closed cooling after use is an ambient hold.</summary>
    [Test]
    public async Task HeatAfterTheFirstCoolReading_IsAnAmbientHold()
    {
        await OffWarmAsync();
        _bench.Hardware.Warm(Room);
        await _bench.PassAsync();

        _bench.Hardware.Warm(Hot);
        await _bench.PassAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.AmbientHold));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.HeatTrip));
        });
    }

    /// <summary>
    /// A restart with cooling after use open counts one heat trip, cause cooling interrupted, on a cool first reading
    /// and a hot one alike, never two, and clears it only after cooling and its hold.
    /// </summary>
    [TestCase(Room)]
    [TestCase(Hot)]
    public async Task ARestartWithCoolingOpen_CountsOneHeatTrip(double firstReading)
    {
        await OffWarmAsync();
        _bench.Hardware.Warm(firstReading);

        var next = await _bench.RestartAsync(_driver);
        await _bench.PassAsync();
        var held = await LightsBench.HealthOf(next);
        _bench.Hardware.Warm(Room);
        await _bench.PassAsync(HoldPasses());

        Assert.Multiple(async () =>
        {
            Assert.That(held, Is.EqualTo(Overheated()));
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.CoolingInterrupted),
                Is.EqualTo(1));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.HeatTrip));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Ok()));
        });
    }

    /// <summary>
    /// A heat trip in the cooling tail whose save is lost, the file before it brought back by a power cut, is still
    /// counted by a new driver on a board already cool.
    /// </summary>
    [Test]
    public async Task ATripLostInTheCoolingTail_IsStillCounted()
    {
        await OffWarmAsync();
        _bench.Platform.FailAt(FolderCall.SyncFolder);
        _bench.Hardware.Warm(Hot);
        await _bench.PassAsync();

        _bench.Platform.CutPower();
        _bench.Hardware.Warm(Room);
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.CoolingInterrupted));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Overheated()));
        });
    }

    /// <summary>A failed save that closes cooling after use leaves it open, so a new driver counts the trip.</summary>
    [Test]
    public async Task AFailedSaveClosingCooling_LeavesItOpen()
    {
        await OffWarmAsync();
        _bench.Platform.FailAt(FolderCall.Rename);
        _bench.Hardware.Warm(Room);
        await _bench.PassAsync();

        await _bench.RestartAsync(_driver);

        Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.CoolingInterrupted));
    }

    /// <summary>Lights switched on, after any held pass has been let go.</summary>
    private async Task OnAsync()
    {
        _bench.Settle();
        await _driver.TurnOnAsync(CancellationToken.None);
    }

    /// <summary>Lights used until the board is warm, then switched off, so cooling after use is open.</summary>
    private async Task OffWarmAsync()
    {
        await OnAsync();
        _bench.Hardware.Warm(Warm);
        await _bench.PassAsync();
        _bench.Settle();
        await _driver.TurnOffAsync(CancellationToken.None);
    }

    /// <summary>How many passes a cool board takes to clear: the hold, and the pass that starts it.</summary>
    private int HoldPasses() =>
        (int)(_bench.Hardware.Limits.ClearingHold / _bench.Hardware.Limits.SamplingPeriod) + 1;

    /// <summary>The lights' health when ok.</summary>
    private static PartHealth Ok() => PartHealth.Ok(DevicePart.InfraredLights);

    /// <summary>The lights' health while held for heat.</summary>
    private static PartHealth Overheated() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.Overheated);

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
