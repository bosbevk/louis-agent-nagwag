using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Loop;

/// <summary>
/// The lights' latest reading, answered from memory: the loop's last trusted pass, as of when its read began, while
/// the driver is qualified and not stopped, its loop runs and the pass is no older than the stale age.
/// </summary>
public sealed class LatestReadingTests
{
    private const double TooMuch = 2.0;

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>A fresh pass is answered with what it read, as of when its read began, not when it answered.</summary>
    [Test]
    public async Task AFreshPass_IsAnswered_AsOfWhenItsReadBegan()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.Warm(31);
        var read = _bench.HoldRead();
        _bench.Tick();
        await read.Reached.WaitAsync(LightsBench.Wait);
        var readBegan = _bench.Time.GetUtcNow();

        // Half a period while the read is held: short of its deadline and of the next tick.
        _bench.Time.Advance(_bench.Hardware.Limits.SamplingPeriod / 2);
        read.Release();
        await LightsBench.EventuallyAsync(() => driver.ReadLatest().Reading.BoardCelsius == Measurement.Of(31));

        var sample = driver.ReadLatest();
        Assert.Multiple(() =>
        {
            Assert.That(sample.Reading, Is.EqualTo(new LightsReading(Measurement.Of(0), Measurement.Of(31))));
            Assert.That(sample.ReadAtUtc, Is.EqualTo(readBegan));
        });
    }

    /// <summary>
    /// With every pass since failing to be trusted, the last trusted one is answered up to the stale age and refused
    /// past it, never handed back old.
    /// </summary>
    [Test]
    public async Task APassPastTheStaleAge_IsAFailedRead_NeverTheOldValue()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.StopMeasuringTemperature();

        _bench.Tick(StalePeriods() - 1);
        var atTheStaleAge = driver.ReadLatest();
        _bench.Tick();

        Assert.Multiple(() =>
        {
            Assert.That(atTheStaleAge.Reading.BoardCelsius, Is.EqualTo(Measurement.Of(25)));
            Assert.That(() => driver.ReadLatest(), RefusedForNoResponse());
        });
    }

    /// <summary>A driver whose stop has begun answers no reading, while its loop runs on behind the stop.</summary>
    [Test]
    public async Task AStoppedDriver_AnswersNoReading()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await _bench.PassAsync();
        var beforeTheStop = driver.ReadLatest();

        // The stop marks the driver stopped at once, then waits for the turn the held pass keeps, so the loop runs on.
        var stop = driver.StopAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(beforeTheStop.Reading.BoardCelsius, Is.EqualTo(Measurement.Of(25)));
            Assert.That(() => driver.ReadLatest(), RefusedForNoResponse());
        });
        _bench.Settle();
        await stop.WaitAsync(LightsBench.Wait);
    }

    /// <summary>
    /// A driver whose qualification was given up on answers no reading, though its first read counted.
    /// </summary>
    [Test]
    public async Task AnUnqualifiedDriver_AnswersNoReading()
    {
        var lit = await _bench.InstalledAndQualifiedAsync();
        await lit.TurnOnAsync(CancellationToken.None);
        await lit.DisposeAsync();
        var driver = _bench.NewDriver();
        using var giveUp = new CancellationTokenSource();
        var token = giveUp.Token;

        // The lit lights' marker is saved again as a lockout after the first read, and that save is held while the
        // caller gives up.
        _bench.Platform.HoldAt(FolderCall.Rename);
        var qualifying = Task.Run(() => driver.QualifyAsync(token));
        Assert.That(_bench.Platform.WaitUntilHeld(LightsBench.Wait), Is.True);
        await giveUp.CancelAsync();
        _bench.Platform.Release();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await qualifying.WaitAsync(LightsBench.Wait),
                Throws.InstanceOf<OperationCanceledException>());
            Assert.That(driver.IsQualified, Is.False);
            Assert.That(() => driver.ReadLatest(), RefusedForNoResponse());
        });
    }

    /// <summary>An ended loop answers no reading, its stale age out of reach, so only the ended loop refuses.</summary>
    [Test]
    public async Task AnEndedLoop_AnswersNoReading()
    {
        await _bench.InstallAsync();
        var port = new BrokenPort(_bench.Hardware) { Limits = LightsBench.LimitsWithStaleAgeOutOfReach() };
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        var whileRunning = driver.ReadLatest();

        // The next pass's read throws, which ends the loop.
        port.IsReadBroken = true;
        _bench.Tick();
        await LightsBench.EventuallyAsync(() => !Answers(driver));

        Assert.Multiple(() =>
        {
            Assert.That(whileRunning.Reading.BoardCelsius, Is.EqualTo(Measurement.Of(25)));
            Assert.That(port.BrokenReads, Is.EqualTo(1));
            Assert.That(() => driver.ReadLatest(), RefusedForNoResponse());
        });
    }

    /// <summary>
    /// A read while an operation holds the driver's turn answers at once from memory, and asks the hardware nothing.
    /// </summary>
    [Test]
    public async Task AReadWhileTheTurnIsHeld_AnswersAtOnce_WithoutTheHardware()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var lookHeld = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var look = driver.ReadOutputAsync(CancellationToken.None);
        await lookHeld.Reached.WaitAsync(LightsBench.Wait);

        // Any read of the hardware from here on would hang at this hold.
        var hardwareRead = _bench.Hardware.Hold(LightsCall.Read);
        var sample = await Task.Run(() => driver.ReadLatest()).WaitAsync(LightsBench.Wait);

        Assert.Multiple(() =>
        {
            Assert.That(sample.Reading.BoardCelsius, Is.EqualTo(Measurement.Of(25)));
            Assert.That(hardwareRead.Reached.IsCompleted, Is.False);
        });
        lookHeld.Release();
        hardwareRead.Release();
        Assert.That(await look.WaitAsync(LightsBench.Wait), Is.EqualTo(LightsOutput.Off));
    }

    /// <summary>
    /// A driver latched by an over-current still answers its latest reading, the one that tripped it.
    /// </summary>
    [Test]
    public async Task ALatchedDriver_StillAnswers()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Hardware.Draw(TooMuch);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.OverCurrent));
            Assert.That(driver.ReadLatest().Reading.CurrentAmps, Is.EqualTo(Measurement.Of(TooMuch)));
        });
    }

    /// <summary>
    /// A driver whose inhibit was asserted still answers its latest reading, the fresh pass the loop read after it.
    /// </summary>
    [Test]
    public async Task AnInhibitedDriver_StillAnswers()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        driver.AssertInhibit();
        _bench.Hardware.Warm(40);

        await _bench.PassAsync();

        Assert.Multiple(async () =>
        {
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.ProtectionLockout));
            Assert.That(driver.ReadLatest().Reading.BoardCelsius, Is.EqualTo(Measurement.Of(40)));
        });
    }

    /// <summary>Whether the driver answers a latest reading now.</summary>
    private static bool Answers(InfraredLightsDriver driver)
    {
        try
        {
            driver.ReadLatest();
            return true;
        }
        catch (PartFailedException)
        {
            return false;
        }
    }

    /// <summary>A read refused as no response from the lights.</summary>
    private static IResolveConstraint RefusedForNoResponse() =>
        Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse);

    /// <summary>How many sampling periods first pass the stale age.</summary>
    private int StalePeriods() =>
        (int)(_bench.Hardware.Limits.StaleAge / _bench.Hardware.Limits.SamplingPeriod) + 1;
}
