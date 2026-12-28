using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hanging;

/// <summary>
/// One line hangs, from the start or in the middle of a night, while somebody walks past the other sensor. The other
/// sensor notices them, the hung one says it gives no response and is back once its line answers, and a stop is held up
/// by neither.
/// </summary>
/// <remarks>
/// The bench's own clock runs every loop's tick on the one thread that moves it, so there a line held in the middle of
/// a run would hold the other line too, by the test's doing. So these run on the computer's clock.
/// </remarks>
public sealed class HangingLineTests
{
    private static readonly PartHealth HeatOk = PartHealth.Ok(DevicePart.HeatSensor);
    private static readonly PartHealth RadarOk = PartHealth.Ok(DevicePart.Radar);

    private static readonly PartHealth HeatUnheard =
        new(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse);

    private static readonly PartHealth RadarUnheard =
        new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

    private HangingBench _bench = null!;

    /// <summary>A fresh driver for each test, not yet started.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new HangingBench();

    /// <summary>Lets go of what a test held, and lets the driver go.</summary>
    [TearDown]
    public async Task DisposeTheBenchAsync() => await _bench.DisposeAsync();

    /// <summary>
    /// The heat sensor's line hangs, and the radar goes on noticing somebody by its frames and its line, past every
    /// bound. The heat sensor is never ok meanwhile, so its "nobody" never counts.
    /// </summary>
    [Test]
    public async Task APirThatHangs_LeavesTheRadarNoticing([Values] bool atTheStart)
    {
        await _bench.StartAndHoldAsync(DevicePart.HeatSensor, atTheStart);
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatUnheard);

        _bench.WalkPastTheRadar(150);
        await LightsBench.EventuallyAsync(() => _bench.Reading?.Radar == new RadarReading(true, 1.5));
        await _bench.PassEveryBoundAsync(_bench.RadarOut);
        await LightsBench.EventuallyAsync(IsTheRadarBack);
        var whileHeld = _bench.HeatHealth;
        _bench.Pir.LetGo();
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatOk);

        // Nothing else was noted, which only a journal that has every note can say.
        await _bench.Driver.NotesWritten.WaitAsync(LightsBench.Wait);
        Assert.That((whileHeld, _bench.Journal.Causes),
            Is.EqualTo((HeatUnheard, new[] { PresenceCause.RadarRecovered })));
    }

    /// <summary>
    /// The radar's line hangs, and the heat sensor goes on noticing somebody, past every bound. The radar, whose frames
    /// keep coming, says so once its line has hung for its own bound.
    /// </summary>
    [Test]
    public async Task ARadarLineThatHangs_LeavesThePirNoticing([Values] bool atTheStart)
    {
        await _bench.StartAndHoldAsync(DevicePart.Radar, atTheStart);

        _bench.Pir.Set(true);
        await LightsBench.EventuallyAsync(() => _bench.Reading?.Heat == new HeatReading(true));
        await _bench.PassEveryBoundAsync(_bench.Pir);
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatOk);
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(PresenceCause.RadarLineLost));
        var whileHeld = _bench.RadarHealth;
        _bench.RadarOut.LetGo();
        await LightsBench.EventuallyAsync(IsTheRadarBack);

        // A line that hung from the start may be lost before enough frames have come to bring the radar up at all.
        Assert.That((whileHeld, _bench.Journal.Causes.TakeLast(2)), Is.EqualTo((RadarUnheard,
            new[] { PresenceCause.RadarLineLost, PresenceCause.RadarRecovered })));
    }

    /// <summary>
    /// A stop beside a line that hangs walks away at its caller's deadline, as from a link that hangs on its close. The
    /// other line isn't read again, the link is closed, and the hung loop ends as soon as its line answers.
    /// </summary>
    [Test]
    public async Task AStopBesideALineThatHangs_EndsAtTheCallersDeadline(
        [Values(DevicePart.HeatSensor, DevicePart.Radar)]
        DevicePart hanging, [Values] bool atTheStart)
    {
        await _bench.StartAndHoldAsync(hanging, atTheStart);
        var link = await _bench.Port.OpenedAsync(1).WaitAsync(LightsBench.Wait);
        var held = _bench.LineOf(hanging);
        var other = _bench.LineOf(hanging == DevicePart.Radar ? DevicePart.HeatSensor : DevicePart.Radar);
        await LightsBench.EventuallyAsync(() => other.Reads >= 3);

        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var stopping = _bench.Driver.StopAsync(deadline.Token);
        await Task.WhenAny(stopping, Task.Delay(LightsBench.Wait));
        var ended = stopping.Status;
        await LightsBench.EventuallyAsync(() => link.IsDisposed);
        var readsAtTheStop = (held.Reads, other.Reads);

        // Nothing should happen now; a loop still running would read its line in this moment.
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var readsAfter = (held.Reads, other.Reads);
        held.LetGo();
        await _bench.Driver.StopAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);

        Assert.That((ended, readsAfter, (held.Reads, other.Reads), _bench.Port.Tries), Is.EqualTo((
            TaskStatus.Canceled, readsAtTheStop, (readsAtTheStop.Item1 + 1, readsAtTheStop.Item2), 1)));
    }

    /// <summary>Whether the radar is ok and its note has come too, which is written a moment after.</summary>
    private bool IsTheRadarBack() =>
        _bench.RadarHealth == RadarOk && _bench.Journal.Causes.LastOrDefault() == PresenceCause.RadarRecovered;
}
