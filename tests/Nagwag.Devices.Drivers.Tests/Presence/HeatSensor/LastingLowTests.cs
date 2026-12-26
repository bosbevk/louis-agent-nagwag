using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Drivers.Tests.Presence.HeatSensor;

/// <summary>
/// Only a low that lasts says that the heat sensor's line can still fall: a loose wire that touches low now and then is
/// stuck all the same, and a working sensor's lows are long enough. The limits are the ones the device runs with.
/// </summary>
public sealed class LastingLowTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private FakeTimeProvider _time = null!;
    private long _start;
    private HeatSensorWatch _watch = null!;
    private List<PresenceCause> _noted = null!;

    /// <summary>A watch that was told nothing yet, on a clock at its start.</summary>
    [SetUp]
    public void MakeTheWatch()
    {
        _time = new FakeTimeProvider();
        _start = _time.GetTimestamp();
        _watch = new HeatSensorWatch(PresenceLimits.Provisional, _time);
        _noted = [];
    }

    /// <summary>
    /// A line high for a minute that touches low for one read every eight seconds is stuck, once, from the first high
    /// read past the bound.
    /// </summary>
    [Test]
    public void ALineThatOnlyTouchesLow_IsStuck()
    {
        List<TimeSpan> faultsAt = [];

        for (var read = 0; read < 600; read++)
        {
            var at = PresenceLimits.Provisional.LinesPeriod * read;
            Read(high: read % 80 != 0, at);
            if (_noted.Count > faultsAt.Count) faultsAt.Add(at);
        }

        Assert.Multiple(() =>
        {
            Assert.That(_noted, Is.EqualTo(new[] { PresenceCause.HeatSensorStuckHigh }));
            Assert.That(faultsAt, Is.EqualTo(new[] { S(10.1) }));
        });
    }

    /// <summary>
    /// The highs and lows a working sensor gives while somebody keeps moving, 1.9 seconds and 2.3, are no fault however
    /// long they go on.
    /// </summary>
    [Test]
    public void AWorkingSensorsLows_KeepItOk()
    {
        for (var read = 0; read < 600; read++)
            Read(high: read % 42 < 19, PresenceLimits.Provisional.LinesPeriod * read);

        Assert.That((_noted, _watch.Report(_time.GetTimestamp())),
            Is.EqualTo((Array.Empty<PresenceCause>(), PartHealth.Ok(DevicePart.HeatSensor))));
    }

    /// <summary>A low of exactly a second starts the stuck time again, and one a tick shorter doesn't.</summary>
    [TestCase(0, ExpectedResult = new PresenceCause[0])]
    [TestCase(1, ExpectedResult = new[] { PresenceCause.HeatSensorStuckHigh })]
    public PresenceCause[] ALow_LastsFromOneSecond(int ticksShort)
    {
        Read(high: false, S(0));
        Read(high: true, S(5));

        Read(high: false, S(9));
        Read(high: false, S(10) - Tick * ticksShort);
        Read(high: true, S(10) + Tick);

        return [.. _noted];
    }

    /// <summary>Two short lows with a high between them don't add up to one that lasts.</summary>
    [Test]
    public void TwoShortLows_DontAddUp()
    {
        Read(high: false, S(0));
        Read(high: true, S(5));

        Read(high: false, S(8));
        Read(high: false, S(8.6));
        Read(high: true, S(8.7));
        Read(high: false, S(8.8));
        Read(high: false, S(9.4));
        Read(high: true, S(10) + Tick);

        Assert.That(_noted, Is.EqualTo(new[] { PresenceCause.HeatSensorStuckHigh }));
    }

    /// <summary>
    /// The first low after a failed read starts the stuck time again at once, however short it is, since nobody knows
    /// what the line did while it couldn't be read.
    /// </summary>
    [Test]
    public void TheFirstLowAfterAFailedRead_StartsTheTimeAgain()
    {
        Read(high: false, S(0));
        _time.Advance(S(50));
        _noted.AddRange(_watch.ObserveUnreadable());

        Read(high: false, S(51));
        Read(high: true, S(51.5));
        Read(high: true, S(61));
        var atTheBound = _noted.ToArray();
        Read(high: true, S(61) + Tick);

        Assert.That((atTheBound, _noted), Is.EqualTo((new[] { PresenceCause.HeatSensorLineUnreadable },
            new[] { PresenceCause.HeatSensorLineUnreadable, PresenceCause.HeatSensorStuckHigh })));
    }

    /// <summary>Tells the watch one read of the line at that time from the start, and keeps what changed.</summary>
    private void Read(bool high, TimeSpan at)
    {
        _time.Advance(at - _time.GetElapsedTime(_start));
        _noted.AddRange(_watch.Observe(high, _time.GetTimestamp()));
    }

    /// <summary>A span of seconds.</summary>
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}
