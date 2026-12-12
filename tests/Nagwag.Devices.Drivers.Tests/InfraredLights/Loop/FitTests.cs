using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Loop;

/// <summary>
/// The deadlines fit the stale age: the longest gap the watchdog can see, from one pass's stamp to the next pass's
/// read answering, with every call in between slow but in time, never latches.
/// </summary>
public sealed class FitTests
{
    private static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(10);

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// With the lights off, a pass whose read and dark read-back each take all but the last moment of their deadline,
    /// then an on whose switch does the same, then the next pass's read likewise, never latch: the lights are lit and
    /// ok, nothing inhibited, monitoring never lost.
    /// </summary>
    [Test]
    public async Task TheSlowestOnAfterADarkPass_NeverLatches()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var read = await HeldPassAsync();
        var nextRead = _bench.Hardware.Hold(LightsCall.Read);
        var readBack = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var switching = _bench.Hardware.Hold(LightsCall.Switch);
        var on = driver.TurnOnAsync(CancellationToken.None);

        await AnswerJustInTimeAsync(read, ReadDeadline(), readBack.Reached);
        await AnswerJustInTimeAsync(readBack, ReadDeadline(), switching.Reached);
        await AnswerJustInTimeAsync(switching, SwitchDeadline(), nextRead.Reached);
        await AnswerJustInTimeAsync(nextRead, ReadDeadline(), on);

        await ThenNothingLatchedAsync(driver);
        Assert.That(_bench.Hardware.IsLit, Is.True);
    }

    /// <summary>
    /// With the lights on, a pass whose read takes all but the last moment of its deadline, then a look whose read-back
    /// does the same, then the next pass's read likewise, never latch: the look answers on, and nothing is inhibited
    /// or lost.
    /// </summary>
    [Test]
    public async Task TheSlowestLookWithTheLightsOn_NeverLatches()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        var read = await HeldPassAsync();
        var nextRead = _bench.Hardware.Hold(LightsCall.Read);
        var readBack = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var look = driver.ReadOutputAsync(CancellationToken.None);

        await AnswerJustInTimeAsync(read, ReadDeadline(), readBack.Reached);
        await AnswerJustInTimeAsync(readBack, ReadDeadline(), nextRead.Reached);
        await AnswerJustInTimeAsync(nextRead, ReadDeadline(), look);

        await ThenNothingLatchedAsync(driver);
        Assert.That(await look, Is.EqualTo(LightsOutput.On));
    }

    /// <summary>The next pass, started on the clock and held at its read.</summary>
    private async Task<HeldCall> HeldPassAsync()
    {
        var read = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await read.Reached.WaitAsync(LightsBench.Wait);
        return read;
    }

    /// <summary>
    /// Lets a held call answer at all but the last moment of its deadline, then waits for what comes next.
    /// </summary>
    private async Task AnswerJustInTimeAsync(HeldCall held, TimeSpan deadline, Task next)
    {
        Advance(deadline - Margin);
        held.Release();
        await next.WaitAsync(LightsBench.Wait);
    }

    /// <summary>
    /// Moves the clock on in steps no longer than a sampling period, so the loop and the watchdog each fire at their
    /// own ticks.
    /// </summary>
    private void Advance(TimeSpan by)
    {
        var period = _bench.Hardware.Limits.SamplingPeriod;
        for (var left = by; left > TimeSpan.Zero; left -= period)
            _bench.Time.Advance(left < period ? left : period);
    }

    /// <summary>
    /// Once the last pass has finished, which a look waiting for the turn proves, nothing was inhibited, monitoring
    /// was never lost, and the lights are ok.
    /// </summary>
    private async Task ThenNothingLatchedAsync(InfraredLightsDriver driver)
    {
        await driver.ReadOutputAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.MonitoringLost));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>How long one switch may take.</summary>
    private TimeSpan SwitchDeadline() => _bench.Hardware.Limits.SwitchDeadline;

    /// <summary>How long one read may take.</summary>
    private TimeSpan ReadDeadline() => _bench.Hardware.Limits.ReadDeadline;
}
