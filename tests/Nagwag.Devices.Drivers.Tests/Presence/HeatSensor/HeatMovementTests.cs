using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;

namespace Nagwag.Devices.Drivers.Tests.Presence.HeatSensor;

/// <summary>
/// Each rise of the heat sensor's own line after a low that lasted is a new movement, also while an older sighting is
/// still held. The limits are the ones the device runs with.
/// </summary>
public sealed class HeatMovementTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private FakeTimeProvider _time = null!;
    private HeatSensorWatch _watch = null!;

    /// <summary>A watch that was told nothing yet.</summary>
    [SetUp]
    public void MakeTheWatch()
    {
        _time = new FakeTimeProvider();
        _watch = new HeatSensorWatch(PresenceLimits.Provisional, _time);
    }

    /// <summary>
    /// One person who kept moving for eighteen seconds gave six highs on the bench, the shortest low 2.182 s long.
    /// All six count, read at the pace of the device.
    /// </summary>
    [Test]
    public void SixHighsOfTheBench_AreSixMovements()
    {
        (double High, double Low)[] bench =
            [(0.660, 4.072), (0.678, 2.713), (0.659, 2.182), (0.692, 2.259), (0.663, 2.271), (1.286, 10.798)];
        Hold(high: false, S(3));

        foreach (var (high, low) in bench)
        {
            Hold(high: true, S(high));
            Hold(high: false, S(low));
        }

        Assert.That(_watch.Movements, Is.EqualTo(6));
    }

    /// <summary>A rise between two samples counts, though the sensor says somebody is there the whole time.</summary>
    [Test]
    public void ARiseWhileASightingIsHeld_IsANewMovement()
    {
        Hold(high: false, S(3));
        Hold(high: true, S(0.7));
        Hold(high: false, S(1.5));
        var held = _watch.Reading(_time.GetTimestamp()).Detected;

        Hold(high: true, S(0.7));

        Assert.That((held, _watch.Movements), Is.EqualTo((true, 2L)));
    }

    /// <summary>A low of exactly a second makes the next high a new movement, and one a tick shorter doesn't.</summary>
    [TestCase(0, ExpectedResult = 2)]
    [TestCase(1, ExpectedResult = 1)]
    public long ALow_CountsFromOneSecond(int ticksShort)
    {
        Hold(high: false, S(3));
        Read(high: true);

        Pass(S(1));
        Read(high: false);
        Pass(S(1) - Tick * ticksShort);
        Read(high: false);
        Pass(S(0.1));
        Read(high: true);

        return _watch.Movements;
    }

    /// <summary>A wire that bounces for a minute, never low for a second, is one movement and no more.</summary>
    [Test]
    public void ABouncingLine_IsOneMovement()
    {
        Hold(high: false, S(3));

        for (var bounce = 0; bounce < 60; bounce++)
        {
            Hold(high: true, S(0.2));
            Hold(high: false, S(0.8));
        }

        Assert.That(_watch.Movements, Is.EqualTo(1));
    }

    /// <summary>A line that is high from the first read is no movement, since nobody saw it rise.</summary>
    [Test]
    public void ALineHighFromTheStart_IsNoMovement_UntilItRested()
    {
        Hold(high: true, S(2));
        var atTheStart = _watch.Movements;

        Hold(high: false, S(2));
        Hold(high: true, S(0.5));

        Assert.That((atTheStart, _watch.Movements), Is.EqualTo((0L, 1L)));
    }

    /// <summary>
    /// A read that fails in the middle of a high makes no movement of the rest of it. One that fails between a lasting
    /// low and a high takes nothing from that high.
    /// </summary>
    [Test]
    public void AFailedRead_NeitherMakesAMovement_NorHidesOne()
    {
        Hold(high: false, S(3));
        Hold(high: true, S(0.5));
        _watch.ObserveUnreadable();
        Hold(high: true, S(0.5));
        var inTheHigh = _watch.Movements;

        Hold(high: false, S(2));
        _watch.ObserveUnreadable();
        Hold(high: true, S(0.5));

        Assert.That((inTheHigh, _watch.Movements), Is.EqualTo((1L, 2L)));
    }

    /// <summary>The line stays at this level for this long, read once a period.</summary>
    private void Hold(bool high, TimeSpan time)
    {
        var period = PresenceLimits.Provisional.LinesPeriod;
        for (var passed = TimeSpan.Zero; passed < time; passed += period)
        {
            Read(high);
            Pass(period);
        }
    }

    /// <summary>Tells the watch one read of the line now.</summary>
    private void Read(bool high) => _watch.Observe(high, _time.GetTimestamp());

    /// <summary>Lets this much time pass.</summary>
    private void Pass(TimeSpan time) => _time.Advance(time);

    /// <summary>A span of seconds.</summary>
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}
